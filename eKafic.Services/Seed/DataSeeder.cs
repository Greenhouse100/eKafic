using System.Reflection;
using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Seed;

/// <summary>
/// Runtime seeder: puni bazu testnim podacima pri prvom pokretanju (ako tabela Korisnici nema zapisa).
/// Lozinke se hashiraju istim PasswordHelper formatom kao i pri registraciji.
/// Datumi rezervacija su relativni u odnosu na trenutak pokretanja, kako bi uvijek postojale i
/// prošle (završene, recenzirane) i buduće (na čekanju, potvrđene) rezervacije.
/// </summary>
public class DataSeeder
{
    public const string TestLozinka = "test";

    private readonly EKaficContext _db;
    private readonly ILogger<DataSeeder> _logger;
    private readonly Random _rnd = new(2026);

    /// <summary>
    /// Kafići sa mirnim prostorom za rad i učenje; ostali aktivni kafići su bašte i terase. Testni gosti imaju jednu od
    /// dvije grupe ukusa, pa uglavnom biraju i bolje ocjenjuju kafiće svoje grupe – to je obrazac koji model preporuke uči.
    /// </summary>
    private static readonly HashSet<string> MirniKafici = new() { "Kafić Sarajevo Centar", "Book & Coffee", "Urban Corner", "Zenit Lounge" };

    /// <summary>Udio rezervacija (u %) koje gost pravi u kafićima svoje grupe ukusa.</summary>
    private const int UdioSvojihKafica = 75;

    /// <summary>
    /// Testni termini se generišu u lokalnom vremenu kafića (radno vrijeme), a pri snimanju
    /// ih EKaficContext.SaveChangesAsync automatski pretvara u UTC.
    /// </summary>
    private static DateTime LokalnoSada => Vrijeme.ULokalno(Vrijeme.UtcSada);

    public DataSeeder(EKaficContext db, ILogger<DataSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await _db.Korisnici.AnyAsync(ct))
        {
            _logger.LogInformation("Baza već sadrži podatke; seed se preskače.");
            return;
        }

        _logger.LogInformation("Pokrećem seed testnih podataka...");
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var referentni = SeedReferentni();
        await _db.SaveChangesAsync(ct);

        var korisnici = SeedKorisnici(referentni);
        await _db.SaveChangesAsync(ct);

        var kafici = SeedKafici(referentni);
        korisnici.Radnici[0].Kafic = kafici[0];
        korisnici.Radnici[1].Kafic = kafici[1];
        await _db.SaveChangesAsync(ct);

        SeedRezervacije(korisnici, kafici, referentni);
        SeedZauzetost(korisnici, kafici);
        await _db.SaveChangesAsync(ct);

        SeedInterakcije(korisnici, kafici);
        await _db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        _logger.LogInformation("Seed završen: {Korisnici} korisnika, {Kafici} kafića, {Rezervacije} rezervacija.",
            korisnici.Svi.Count, kafici.Count, await _db.Rezervacije.CountAsync(ct));
    }

    // ------------------------------------------------------------------ referentni podaci

    private sealed class Referentni
    {
        public Dictionary<string, Grad> Gradovi { get; } = new();
        public Dictionary<string, Zona> Zone { get; } = new();
        public Dictionary<string, OblikStola> Oblici { get; } = new();
        public Dictionary<string, Pogodnost> Pogodnosti { get; } = new();
        public Dictionary<string, RazlogOtkazivanja> Razlozi { get; } = new();
        public Dictionary<string, Uloga> Uloge { get; } = new();
    }

    private Referentni SeedReferentni()
    {
        var r = new Referentni();

        var bih = new Drzava { Naziv = "Bosna i Hercegovina" };
        var hr = new Drzava { Naziv = "Hrvatska" };
        var srb = new Drzava { Naziv = "Srbija" };
        _db.Drzave.AddRange(bih, hr, srb);

        foreach (var (naziv, drzava) in new[]
                 {
                     ("Sarajevo", bih), ("Mostar", bih), ("Tuzla", bih), ("Bihać", bih), ("Zenica", bih), ("Banja Luka", bih),
                     ("Zagreb", hr), ("Split", hr), ("Beograd", srb)
                 })
        {
            r.Gradovi[naziv] = new Grad { Naziv = naziv, Drzava = drzava };
        }

        _db.Gradovi.AddRange(r.Gradovi.Values);

        foreach (var naziv in new[] { "Unutra", "Terasa", "Galerija", "Bašta" })
        {
            r.Zone[naziv] = new Zona { Naziv = naziv };
        }

        foreach (var naziv in new[] { "Pravougaoni", "Okrugli", "Kvadratni", "Šank" })
        {
            r.Oblici[naziv] = new OblikStola { Naziv = naziv };
        }

        foreach (var naziv in new[] { "Wi-Fi", "Utičnice", "Nepušački prostor", "Terasa", "Pristup za invalidska kolica", "Kućni ljubimci", "Parking", "Klima uređaj" })
        {
            r.Pogodnosti[naziv] = new Pogodnost { Naziv = naziv };
        }

        foreach (var naziv in new[] { "Promjena plana", "Bolest", "Kašnjenje", "Pronašao/la drugo mjesto", "Kafić zatvoren", "Ostalo" })
        {
            r.Razlozi[naziv] = new RazlogOtkazivanja { Naziv = naziv };
        }

        r.Uloge[Roles.Admin] = new Uloga { Naziv = Roles.Admin };
        r.Uloge[Roles.Korisnik] = new Uloga { Naziv = Roles.Korisnik };
        r.Uloge[Roles.Radnik] = new Uloga { Naziv = Roles.Radnik };

        _db.Zone.AddRange(r.Zone.Values);
        _db.ObliciStola.AddRange(r.Oblici.Values);
        _db.Pogodnosti.AddRange(r.Pogodnosti.Values);
        _db.RazloziOtkazivanja.AddRange(r.Razlozi.Values);
        _db.Uloge.AddRange(r.Uloge.Values);
        return r;
    }

    // ------------------------------------------------------------------ korisnici

    private sealed class Korisnici
    {
        public Korisnik Admin { get; set; } = null!;
        public Korisnik Mobile { get; set; } = null!;
        public List<Korisnik> Klijenti { get; } = new();
        public List<Korisnik> Radnici { get; } = new();
        public List<Korisnik> Svi { get; } = new();

        /// <summary>Gosti koji vole mirne kafiće (svaki drugi, uključujući "mobile"); ostali vole bašte i terase.</summary>
        public HashSet<Korisnik> VoleMirne { get; } = new();

        public bool SvojKafic(Korisnik korisnik, Kafic kafic) => VoleMirne.Contains(korisnik) == MirniKafici.Contains(kafic.Naziv);
    }

    private Korisnici SeedKorisnici(Referentni r)
    {
        var k = new Korisnici();

        Korisnik Napravi(string ime, string prezime, string korisnickoIme, string email, string? telefon, string grad, string uloga, int danaRanije)
        {
            var salt = PasswordHelper.GenerateSalt();
            var korisnik = new Korisnik
            {
                Ime = ime,
                Prezime = prezime,
                KorisnickoIme = korisnickoIme,
                Email = email,
                Telefon = telefon,
                Grad = r.Gradovi[grad],
                LozinkaSalt = salt,
                LozinkaHash = PasswordHelper.Hash(TestLozinka, salt),
                Aktivan = true,
                DatumRegistracije = LokalnoSada.Date.AddDays(-danaRanije).AddHours(10)
            };
            korisnik.Uloge.Add(new KorisnikUloga { Uloga = r.Uloge[uloga] });
            _db.Korisnici.Add(korisnik);
            k.Svi.Add(korisnik);
            return korisnik;
        }

        k.Admin = Napravi("Admin", "eKafić", "desktop", "admin@ekafic.ba", "+387 33 100 200", "Sarajevo", Roles.Admin, 120);
        Napravi("Selma", "Admin", "admin2", "selma.admin@ekafic.ba", "+387 36 100 200", "Mostar", Roles.Admin, 110);

        // Radnici kafića (kafić im se dodjeljuje nakon što se kafići kreiraju).
        k.Radnici.Add(Napravi("Mirza", "Ćosić", "radnik", "mirza.cosic@ekafic.ba", "+387 61 200 300", "Sarajevo", Roles.Radnik, 90));
        k.Radnici.Add(Napravi("Ena", "Bašić", "radnik2", "ena.basic@ekafic.ba", "+387 62 200 300", "Sarajevo", Roles.Radnik, 85));

        k.Mobile = Napravi("Amar", "Hodžić", "mobile", "amar.hodzic@mail.ba", "+387 61 123 456", "Sarajevo", Roles.Korisnik, 100);
        k.Klijenti.Add(k.Mobile);

        foreach (var (ime, prezime, user, grad) in new[]
                 {
                     ("Lejla", "Kovač", "lejla.k", "Sarajevo"), ("Emir", "Begić", "emir.b", "Mostar"), ("Sara", "Mehić", "sara.m", "Sarajevo"),
                     ("Haris", "Delić", "haris.d", "Tuzla"), ("Ajla", "Softić", "ajla.s", "Mostar"), ("Tarik", "Hasić", "tarik.h", "Bihać"),
                     ("Amina", "Jusić", "amina.j", "Zenica"), ("Kenan", "Mujić", "kenan.m", "Sarajevo"), ("Lamija", "Omerović", "lamija.o", "Tuzla"),
                     ("Dino", "Karić", "dino.k", "Banja Luka")
                 })
        {
            k.Klijenti.Add(Napravi(ime, prezime, user, $"{user}@mail.ba", $"+387 6{_rnd.Next(0, 6)} {_rnd.Next(100, 999)} {_rnd.Next(100, 999)}",
                grad, Roles.Korisnik, _rnd.Next(30, 95)));
        }

        foreach (var klijent in k.Klijenti.Where((_, i) => i % 2 == 0))
        {
            k.VoleMirne.Add(klijent);
        }

        var neaktivan = Napravi("Nedim", "Pašić", "nedim.p", "nedim.p@mail.ba", null, "Sarajevo", Roles.Korisnik, 60);
        neaktivan.Aktivan = false;

        return k;
    }

    // ------------------------------------------------------------------ kafići i stolovi

    /// <summary>Kafić koji gost bira: u zadanom procentu slučajeva iz svoje grupe ukusa, inače iz druge.</summary>
    private Kafic IzaberiKafic(Korisnici k, Korisnik korisnik, List<Kafic> kafici, int procenatSvojih = UdioSvojihKafica)
    {
        var svoji = kafici.Where(x => k.SvojKafic(korisnik, x)).ToList();
        var ostali = kafici.Where(x => !k.SvojKafic(korisnik, x)).ToList();
        var izbor = ostali.Count == 0 || _rnd.Next(100) < procenatSvojih ? svoji : ostali;
        return izbor[_rnd.Next(izbor.Count)];
    }

    private sealed record KaficSeed(string Naziv, string Grad, string Adresa, double Lat, double Lng, string Telefon, string Opis,
        string[] Pogodnosti, int Otvara, int Zatvara, int OtvaraVikend, int ZatvaraVikend, bool NedjeljaZatvoreno, string[] Zone);

    private List<Kafic> SeedKafici(Referentni r)
    {
        var podaci = new[]
        {
            new KaficSeed("Kafić Sarajevo Centar", "Sarajevo", "Ferhadija 12", 43.8590, 18.4240, "+387 33 123 456",
                "Mirna atmosfera u centru grada, idealno za rad i sastanke.",
                new[] { "Wi-Fi", "Utičnice", "Nepušački prostor", "Pristup za invalidska kolica" }, 8 * 60, 23 * 60, 9 * 60, 24 * 60, false, new[] { "Unutra", "Galerija" }),
            new KaficSeed("Book & Coffee", "Sarajevo", "Zmaja od Bosne 8", 43.8563, 18.3996, "+387 33 222 333",
                "Knjižara i kafić na jednom mjestu – tiho mjesto za čitanje i učenje.",
                new[] { "Wi-Fi", "Utičnice", "Nepušački prostor", "Klima uređaj" }, 8 * 60, 22 * 60, 10 * 60, 22 * 60, false, new[] { "Unutra", "Terasa" }),
            new KaficSeed("Bašta Neretva", "Mostar", "Kujundžiluk 5", 43.3371, 17.8150, "+387 36 444 555",
                "Bašta sa pogledom na Neretvu, posebno lijepa u večernjim satima.",
                new[] { "Terasa", "Kućni ljubimci", "Wi-Fi" }, 9 * 60, 24 * 60, 9 * 60, 24 * 60, false, new[] { "Bašta", "Terasa" }),
            new KaficSeed("Stari Most Café", "Mostar", "Onešćukova 3", 43.3375, 17.8148, "+387 36 555 666",
                "Tradicionalna bosanska kafa na par koraka od Starog mosta.",
                new[] { "Terasa", "Wi-Fi" }, 8 * 60, 23 * 60, 8 * 60, 23 * 60, false, new[] { "Unutra", "Terasa" }),
            new KaficSeed("Urban Corner", "Tuzla", "Trg slobode 1", 44.5384, 18.6763, "+387 35 111 222",
                "Moderan kafić sa specijalitetima kafe i dobrom muzikom.",
                new[] { "Wi-Fi", "Utičnice", "Klima uređaj", "Parking" }, 7 * 60, 23 * 60, 9 * 60, 24 * 60, false, new[] { "Unutra", "Terasa" }),
            new KaficSeed("Kafeterija Bihać", "Bihać", "Bosanska 22", 44.8169, 15.8708, "+387 37 333 444",
                "Pržionica kafe sa vlastitim mješavinama i domaćim kolačima.",
                new[] { "Wi-Fi", "Nepušački prostor", "Kućni ljubimci" }, 7 * 60, 21 * 60, 8 * 60, 22 * 60, true, new[] { "Unutra", "Bašta" }),
            new KaficSeed("Zenit Lounge", "Zenica", "Maršala Tita 45", 44.2017, 17.9078, "+387 32 222 111",
                "Lounge bar sa udobnim foteljama i velikim prostorom za grupe.",
                new[] { "Wi-Fi", "Utičnice", "Klima uređaj", "Parking", "Pristup za invalidska kolica" }, 8 * 60, 24 * 60, 10 * 60, 24 * 60, false, new[] { "Unutra", "Galerija" }),
            new KaficSeed("Kastel Café", "Banja Luka", "Kralja Petra I 10", 44.7722, 17.1910, "+387 51 333 222",
                "Kafić u blizini tvrđave Kastel sa velikom terasom.",
                new[] { "Terasa", "Wi-Fi", "Parking" }, 8 * 60, 23 * 60, 9 * 60, 24 * 60, false, new[] { "Unutra", "Terasa" }),
            new KaficSeed("Vijećnica Coffee", "Sarajevo", "Obala Kulina bana 1", 43.8592, 18.4335, "+387 33 777 888",
                "Specialty kafa i brunch pored Vijećnice.",
                new[] { "Wi-Fi", "Terasa", "Nepušački prostor", "Kućni ljubimci" }, 8 * 60, 22 * 60, 9 * 60, 22 * 60, false, new[] { "Unutra", "Terasa" }),
            new KaficSeed("Mlin Café", "Tuzla", "Soni trg 4", 44.5395, 18.6740, "+387 35 444 333",
                "Kafić u starom mlinu, idealan za druženje u većim grupama.",
                new[] { "Wi-Fi", "Parking", "Klima uređaj" }, 9 * 60, 23 * 60, 9 * 60, 24 * 60, true, new[] { "Unutra", "Bašta" })
        };

        var kafici = new List<Kafic>();
        for (var i = 0; i < podaci.Length; i++)
        {
            var p = podaci[i];
            var kafic = new Kafic
            {
                Naziv = p.Naziv,
                Grad = r.Gradovi[p.Grad],
                Adresa = p.Adresa,
                Latitude = p.Lat,
                Longitude = p.Lng,
                Telefon = p.Telefon,
                Email = $"info@{new string(p.Naziv.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray())}.ba",
                Opis = p.Opis,
                Aktivan = true,
                DatumKreiranja = LokalnoSada.Date.AddDays(-150 + i),
                Slika = UcitajSliku($"kafic{i + 1}.jpg")
            };

            for (var dan = 1; dan <= 7; dan++)
            {
                var vikend = dan >= 6;
                kafic.RadnoVrijeme.Add(new RadnoVrijeme
                {
                    DanUSedmici = dan,
                    OtvaraMinuta = vikend ? p.OtvaraVikend : p.Otvara,
                    ZatvaraMinuta = vikend ? p.ZatvaraVikend : p.Zatvara,
                    Zatvoreno = dan == 7 && p.NedjeljaZatvoreno
                });
            }

            foreach (var pogodnost in p.Pogodnosti)
            {
                kafic.Pogodnosti.Add(new KaficPogodnost { Pogodnost = r.Pogodnosti[pogodnost] });
            }

            kafic.Galerija.Add(new KaficSlika { Slika = UcitajSliku($"kafic{i + 1}_b.jpg"), DatumDodavanja = kafic.DatumKreiranja });

            DodajStolove(kafic, p.Zone, r);
            _db.Kafici.Add(kafic);
            kafici.Add(kafic);
        }

        // Jedan neaktivan kafić (za demonstraciju filtera i deaktivacije).
        kafici[^1].Aktivan = false;
        return kafici;
    }

    private void DodajStolove(Kafic kafic, string[] zone, Referentni r)
    {
        // Raspored: prva zona ima 8 stolova (pravougaoni, okrugli i šank), druga 5 stolova.
        var prva = new (string Oznaka, string Oblik, int Mjesta, double X, double Y)[]
        {
            ("S1", "Pravougaoni", 4, 0.12, 0.15), ("S2", "Pravougaoni", 4, 0.38, 0.15), ("S3", "Pravougaoni", 6, 0.64, 0.15),
            ("S4", "Okrugli", 2, 0.12, 0.50), ("S5", "Okrugli", 2, 0.38, 0.50), ("S6", "Okrugli", 2, 0.64, 0.50),
            ("S7", "Pravougaoni", 8, 0.20, 0.82), ("Š1", "Šank", 5, 0.62, 0.82)
        };
        var druga = new (string Oznaka, string Oblik, int Mjesta, double X, double Y)[]
        {
            ("T1", "Kvadratni", 4, 0.15, 0.25), ("T2", "Kvadratni", 2, 0.45, 0.25), ("T3", "Kvadratni", 4, 0.75, 0.25),
            ("T4", "Okrugli", 4, 0.30, 0.70), ("T5", "Pravougaoni", 6, 0.65, 0.70)
        };

        foreach (var s in prva)
        {
            kafic.Stolovi.Add(new Sto { Oznaka = s.Oznaka, OblikStola = r.Oblici[s.Oblik], BrojMjesta = s.Mjesta, PozicijaX = s.X, PozicijaY = s.Y, Zona = r.Zone[zone[0]], Aktivan = true });
        }

        foreach (var s in druga)
        {
            kafic.Stolovi.Add(new Sto { Oznaka = s.Oznaka, OblikStola = r.Oblici[s.Oblik], BrojMjesta = s.Mjesta, PozicijaX = s.X, PozicijaY = s.Y, Zona = r.Zone[zone[1]], Aktivan = true });
        }
    }

    // ------------------------------------------------------------------ rezervacije

    private void SeedRezervacije(Korisnici k, List<Kafic> kafici, Referentni r)
    {
        var sada = LokalnoSada;
        var aktivniKafici = kafici.Where(x => x.Aktivan).ToList();
        var rezervacije = new List<Rezervacija>();
        var brojac = 1;

        Rezervacija? Kreiraj(Korisnik korisnik, Kafic kafic, DateTime dan, int satPocetka, int trajanjeMinuta, int brojOsoba)
        {
            var rv = kafic.RadnoVrijeme.First(x => x.DanUSedmici == DateHelper.DanUSedmici(dan));
            var pocetak = dan.Date.AddHours(satPocetka);
            var kraj = pocetak.AddMinutes(trajanjeMinuta);
            var odMin = DateHelper.MinuteOdPonoci(pocetak);
            var doMin = kraj.Date == pocetak.Date ? DateHelper.MinuteOdPonoci(kraj) : 1440;
            if (rv.Zatvoreno || odMin < rv.OtvaraMinuta || doMin > rv.ZatvaraMinuta || kraj.Date > pocetak.Date.AddDays(1))
            {
                return null;
            }

            var sto = kafic.Stolovi.Where(s => s.BrojMjesta >= brojOsoba)
                .OrderBy(s => s.BrojMjesta).ThenBy(_ => _rnd.Next())
                .FirstOrDefault(s => !rezervacije.Any(x => x.Sto == s && x.Pocetak < kraj && x.Kraj > pocetak));
            if (sto == null || rezervacije.Any(x => x.Korisnik == korisnik && x.Pocetak < kraj && x.Kraj > pocetak))
            {
                return null;
            }

            var kreirana = pocetak.AddDays(-_rnd.Next(1, 6)).AddHours(-_rnd.Next(0, 8));
            if (kreirana > sada)
            {
                kreirana = sada.AddHours(-_rnd.Next(1, 12));
            }

            var rez = new Rezervacija
            {
                Sifra = $"R-{pocetak:yyyy}-{100000 + brojac++}",
                Korisnik = korisnik,
                Sto = sto,
                Pocetak = pocetak,
                Kraj = kraj,
                BrojOsoba = brojOsoba,
                DatumKreiranja = kreirana,
                PodsjetnikPoslan = pocetak < sada
            };
            rez.Status = StatusRezervacije.NaCekanju;
            rez.Historija.Add(new RezervacijaHistorija
            {
                NoviStatus = StatusRezervacije.NaCekanju,
                IzvrsioKorisnik = korisnik,
                Datum = kreirana,
                Napomena = "Zahtjev za rezervaciju poslan putem mobilne aplikacije."
            });
            rezervacije.Add(rez);
            return rez;
        }

        void Promijeni(Rezervacija rez, StatusRezervacije novi, Korisnik izvrsio, DateTime datum, string? napomena)
        {
            rez.Historija.Add(new RezervacijaHistorija
            {
                StariStatus = rez.Status,
                NoviStatus = novi,
                IzvrsioKorisnik = izvrsio,
                Datum = datum,
                Napomena = napomena
            });
            rez.Status = novi;
        }

        // Prošle rezervacije (zadnjih 60 dana): većinom završene, dio otkazanih i odbijenih.
        for (var danaUnazad = 60; danaUnazad >= 1; danaUnazad--)
        {
            var dan = sada.Date.AddDays(-danaUnazad);
            var broj = _rnd.Next(2, 6);
            for (var i = 0; i < broj; i++)
            {
                var korisnik = k.Klijenti[_rnd.Next(k.Klijenti.Count)];
                var kafic = IzaberiKafic(k, korisnik, aktivniKafici);
                var rez = Kreiraj(korisnik, kafic, dan, _rnd.Next(9, 21), _rnd.Next(2, 7) * 30, _rnd.Next(1, 7));
                if (rez == null) continue;

                var ishod = _rnd.Next(100);
                if (ishod < 75)
                {
                    Promijeni(rez, StatusRezervacije.Potvrdjena, k.Admin, rez.DatumKreiranja.AddHours(1), null);
                    Promijeni(rez, StatusRezervacije.Zavrsena, k.Admin, rez.Kraj.AddMinutes(15), null);
                }
                else if (ishod < 88)
                {
                    var razlog = r.Razlozi.Values.ElementAt(_rnd.Next(0, 4));
                    rez.RazlogOtkazivanja = razlog;
                    Promijeni(rez, StatusRezervacije.Otkazana, korisnik, rez.Pocetak.AddHours(-_rnd.Next(3, 24)), razlog.Naziv);
                }
                else
                {
                    rez.RazlogOdbijanja = "Svi stolovi u traženom terminu su zauzeti zbog privatnog događaja.";
                    Promijeni(rez, StatusRezervacije.Odbijena, k.Admin, rez.DatumKreiranja.AddHours(2), rez.RazlogOdbijanja);
                }
            }
        }

        // Buduće rezervacije (narednih 14 dana): na čekanju i potvrđene.
        for (var dana = 1; dana <= 14; dana++)
        {
            var dan = sada.Date.AddDays(dana);
            var broj = _rnd.Next(1, 4);
            for (var i = 0; i < broj; i++)
            {
                var korisnik = k.Klijenti[1 + _rnd.Next(k.Klijenti.Count - 1)];
                var kafic = IzaberiKafic(k, korisnik, aktivniKafici);
                var rez = Kreiraj(korisnik, kafic, dan, _rnd.Next(10, 20), _rnd.Next(2, 5) * 30, _rnd.Next(1, 6));
                if (rez != null && _rnd.Next(2) == 0)
                {
                    Promijeni(rez, StatusRezervacije.Potvrdjena, k.Admin, rez.DatumKreiranja.AddHours(1), null);
                }
            }
        }

        // Predvidivi scenariji za testnog korisnika "mobile" (za demonstraciju svih statusa).
        var centar = aktivniKafici[0];
        var book = aktivniKafici[1];
        var basta = aktivniKafici[2];

        var naCekanju = Kreiraj(k.Mobile, centar, PrviRadniDan(centar, sada.Date.AddDays(2)), 18, 120, 4);
        if (naCekanju != null) naCekanju.Napomena = "Rođendan, molimo sto uz prozor.";

        var potvrdjena = Kreiraj(k.Mobile, book, PrviRadniDan(book, sada.Date.AddDays(3)), 10, 120, 2);
        if (potvrdjena != null) Promijeni(potvrdjena, StatusRezervacije.Potvrdjena, k.Admin, potvrdjena.DatumKreiranja.AddHours(1), null);

        var potvrdjena2 = Kreiraj(k.Mobile, basta, PrviRadniDan(basta, sada.Date.AddDays(9)), 20, 120, 6);
        if (potvrdjena2 != null) Promijeni(potvrdjena2, StatusRezervacije.Potvrdjena, k.Admin, potvrdjena2.DatumKreiranja.AddHours(3), null);

        // Završena bez recenzije (korisnik je može ocijeniti u aplikaciji).
        var zaRecenziju = Kreiraj(k.Mobile, centar, PrviRadniDan(centar, sada.Date.AddDays(-1)), 9, 90, 1);
        if (zaRecenziju != null)
        {
            Promijeni(zaRecenziju, StatusRezervacije.Potvrdjena, k.Admin, zaRecenziju.DatumKreiranja.AddHours(1), null);
            Promijeni(zaRecenziju, StatusRezervacije.Zavrsena, k.Admin, zaRecenziju.Kraj.AddMinutes(10), null);
        }

        // Zahtjevi na čekanju za administratora (desktop) u narednim danima.
        foreach (var klijent in k.Klijenti.Skip(1).Take(4))
        {
            Kreiraj(klijent, IzaberiKafic(k, klijent, aktivniKafici), sada.Date.AddDays(_rnd.Next(1, 6)), _rnd.Next(11, 19), 90, _rnd.Next(1, 4));
        }

        _db.Rezervacije.AddRange(rezervacije);

        // Recenzije za većinu završenih rezervacija: kafiće svoje grupe ukusa gost ocjenjuje sa 4–5, ostale sa 2–3
        // (uz povremeno odstupanje za jednu ocjenu).
        var komentariMirni = new[]
        {
            "Odlično mjesto za učenje, mirno i ima utičnica.", "Brza usluga, rezervacija potvrđena za 5 minuta.",
            "Ugodan prostor, sto je bio spreman na vrijeme.", "Tiho i udobno, idealno za sastanak.", null
        };
        var komentariTerasa = new[]
        {
            "Preporučujem terasu, lijep pogled.", "Ljubazno osoblje i dobra muzika.", "Bašta je prava stvar za ljetne večeri.",
            "Brza usluga, rezervacija potvrđena za 5 minuta.", null
        };
        var komentariSlabiji = new[]
        {
            "Kafa odlična, malo bučno u večernjim satima.", "Solidno, ali gužva vikendom.",
            "Usluga korektna, ali prostor nije baš za mene.", null
        };

        foreach (var rez in rezervacije.Where(x => x.Status == StatusRezervacije.Zavrsena && x != zaRecenziju))
        {
            if (_rnd.Next(100) >= 70) continue;

            var svoj = k.SvojKafic(rez.Korisnik, rez.Sto.Kafic);
            var odstupanje = _rnd.Next(100) < 15 ? _rnd.Next(-1, 2) : 0;
            var ocjena = Math.Clamp((svoj ? 4 : 2) + _rnd.Next(0, 2) + odstupanje, 1, 5);
            var komentari = ocjena <= 3 ? komentariSlabiji : MirniKafici.Contains(rez.Sto.Kafic.Naziv) ? komentariMirni : komentariTerasa;
            _db.Recenzije.Add(new Recenzija
            {
                Rezervacija = rez,
                Korisnik = rez.Korisnik,
                Kafic = rez.Sto.Kafic,
                Ocjena = ocjena,
                OcjenaUsluga = Math.Clamp(ocjena + _rnd.Next(-1, 2), 1, 5),
                OcjenaAtmosfera = Math.Clamp(ocjena + _rnd.Next(-1, 2), 1, 5),
                Komentar = komentari[_rnd.Next(komentari.Length)],
                Datum = rez.Kraj.AddHours(_rnd.Next(1, 30)) > sada ? sada : rez.Kraj.AddHours(_rnd.Next(1, 30))
            });
        }
    }

    private static DateTime PrviRadniDan(Kafic kafic, DateTime od)
    {
        var dan = od;
        while (kafic.RadnoVrijeme.First(x => x.DanUSedmici == DateHelper.DanUSedmici(dan)).Zatvoreno)
        {
            dan = dan.AddDays(1);
        }

        return dan;
    }

    // ------------------------------------------------------------------ zauzetost stolova (gosti bez rezervacije)

    /// <summary>
    /// Evidencija zauzetosti stolova za zadnje 4 sedmice (kao da su je unosili radnici), kako bi analiza
    /// gužve imala podatke. Gužva je veća navečer i vikendom; svaki kafić ima malo drugačiji profil.
    /// </summary>
    private void SeedZauzetost(Korisnici k, List<Kafic> kafici)
    {
        var sada = LokalnoSada;
        for (var i = 0; i < kafici.Count; i++)
        {
            var kafic = kafici[i];
            if (!kafic.Aktivan)
            {
                continue;
            }

            var unio = k.Radnici.FirstOrDefault(r => r.Kafic == kafic) ?? k.Admin;
            var stolovi = kafic.Stolovi.ToList();
            var slobodanOd = stolovi.ToDictionary(s => s, _ => DateTime.MinValue);
            var vrhNavecer = i % 2 == 0 ? 20 : 18;
            var jakoJutro = i % 3 == 1;

            for (var dana = 28; dana >= 1; dana--)
            {
                var dan = sada.Date.AddDays(-dana);
                var danUSedmici = DateHelper.DanUSedmici(dan);
                var rv = kafic.RadnoVrijeme.First(x => x.DanUSedmici == danUSedmici);
                if (rv.Zatvoreno)
                {
                    continue;
                }

                var faktorDana = danUSedmici switch { 5 or 6 => 1.5, 7 => 1.1, 1 or 2 => 0.7, _ => 1.0 };
                for (var sat = rv.OtvaraMinuta / 60; (sat + 1) * 60 <= rv.ZatvaraMinuta; sat++)
                {
                    var tezina = 0.15 + Math.Exp(-Math.Pow(sat - vrhNavecer, 2) / 4.0) + (jakoJutro ? 0.6 * Math.Exp(-Math.Pow(sat - 9, 2) / 2.0) : 0);
                    var dolazaka = (int)Math.Round(tezina * faktorDana * stolovi.Count * 0.3 * (0.7 + _rnd.NextDouble() * 0.6));
                    for (var d = 0; d < dolazaka; d++)
                    {
                        var pocetak = dan.AddHours(sat).AddMinutes(_rnd.Next(0, 60));
                        var kraj = pocetak.AddMinutes(_rnd.Next(40, 121));
                        var zatvara = dan.AddMinutes(rv.ZatvaraMinuta);
                        if (kraj > zatvara)
                        {
                            kraj = zatvara;
                        }

                        var sto = stolovi.FirstOrDefault(s => slobodanOd[s] <= pocetak && s.Aktivan && s.BrojMjesta <= 6 + _rnd.Next(0, 3));
                        if (sto == null || kraj <= pocetak)
                        {
                            continue;
                        }

                        slobodanOd[sto] = kraj;
                        sto.EvidencijaZauzetosti.Add(new ZauzetostStola { Zauzet = true, Datum = pocetak, Korisnik = unio });
                        sto.EvidencijaZauzetosti.Add(new ZauzetostStola { Zauzet = false, Datum = kraj, Korisnik = unio });
                    }

                    // Stolovi se u rasporedu biraju redom; miješanje daje ravnomjernije zauzeće.
                    stolovi = stolovi.OrderBy(_ => _rnd.Next()).ToList();
                }
            }
        }

        // Kafić radnika: dva stola su trenutno zauzeta (ako kafić sada radi).
        var kaficRadnika = k.Radnici[0].Kafic!;
        var rvDanas = kaficRadnika.RadnoVrijeme.First(x => x.DanUSedmici == DateHelper.DanUSedmici(sada));
        var minuta = DateHelper.MinuteOdPonoci(sada);
        if (!rvDanas.Zatvoreno && minuta >= rvDanas.OtvaraMinuta + 40 && minuta < rvDanas.ZatvaraMinuta)
        {
            foreach (var sto in kaficRadnika.Stolovi.Where(s => s.Oznaka is "S4" or "S5"))
            {
                sto.TrenutnoZauzet = true;
                sto.ZauzetOd = sada.AddMinutes(-35);
                sto.EvidencijaZauzetosti.Add(new ZauzetostStola { Zauzet = true, Datum = sto.ZauzetOd.Value, Korisnik = k.Radnici[0] });
            }
        }
    }

    // ------------------------------------------------------------------ omiljeni, pregledi, notifikacije

    private void SeedInterakcije(Korisnici k, List<Kafic> kafici)
    {
        // Rezervacije su već snimljene (vremena su sada u UTC-u), pa se i ovdje radi u UTC-u.
        var sada = Vrijeme.UtcSada;
        var aktivniKafici = kafici.Where(x => x.Aktivan).ToList();
        foreach (var korisnik in k.Klijenti)
        {
            // Omiljeni kafići su iz grupe ukusa gosta, a pregledi uglavnom (70 %).
            var omiljeni = aktivniKafici.Where(x => k.SvojKafic(korisnik, x)).OrderBy(_ => _rnd.Next()).Take(_rnd.Next(1, 4)).ToList();
            foreach (var kafic in omiljeni)
            {
                _db.OmiljeniKafici.Add(new OmiljeniKafic { Korisnik = korisnik, Kafic = kafic, DatumDodavanja = sada.AddDays(-_rnd.Next(1, 40)) });
            }

            for (var i = 0; i < _rnd.Next(3, 10); i++)
            {
                var kafic = IzaberiKafic(k, korisnik, aktivniKafici, 70);
                _db.PreglediKafica.Add(new PregledKafica { Korisnik = korisnik, Kafic = kafic, Datum = sada.AddDays(-_rnd.Next(0, 25)).AddHours(-_rnd.Next(0, 12)) });
            }
        }

        // Notifikacije za testnog korisnika (dio nepročitanih).
        var mojeRezervacije = _db.ChangeTracker.Entries<Rezervacija>().Select(e => e.Entity)
            .Where(r => r.Korisnik == k.Mobile).OrderByDescending(r => r.DatumKreiranja).ToList();

        // Isti tekstovi kao obavijesti koje šalje RezervacijaService (termin, sto i broj gostiju).
        var redni = 0;
        foreach (var rez in mojeRezervacije.Take(6))
        {
            var kafic = rez.Sto.Kafic.Naziv;
            var termin = RezervacijaObavijesti.Termin(rez);
            var gosti = RezervacijaObavijesti.BrojGostiju(rez.BrojOsoba);
            var (naslov, tekst) = rez.Status switch
            {
                StatusRezervacije.Potvrdjena => ("Rezervacija potvrđena", $"Vaša rezervacija u „{kafic}“ za {termin} (sto {rez.Sto.Oznaka}, {gosti}) je potvrđena. Vidimo se!"),
                StatusRezervacije.Zavrsena => ("Ocijeni posjetu", $"Kako vam je bilo u „{kafic}“? Ostavite recenziju za posjetu {Vrijeme.ULokalno(rez.Pocetak):dd.MM.yyyy.}."),
                StatusRezervacije.Odbijena => ("Rezervacija odbijena", $"Vaša rezervacija u „{kafic}“ za {termin} je odbijena. Razlog: {rez.RazlogOdbijanja}"),
                StatusRezervacije.Otkazana => ("Rezervacija otkazana", $"Otkazali ste rezervaciju u „{kafic}“ za {termin}."),
                _ => ("Zahtjev poslan", $"Zahtjev za rezervaciju u „{kafic}“ ({termin}, sto {rez.Sto.Oznaka}, {gosti}) je poslan i čeka potvrdu.")
            };

            _db.Notifikacije.Add(new Notifikacija
            {
                Korisnik = k.Mobile,
                Rezervacija = rez,
                Naslov = naslov,
                Tekst = tekst,
                Datum = rez.Historija.Max(h => h.Datum) > sada ? sada.AddMinutes(-5 * (redni + 1)) : rez.Historija.Max(h => h.Datum),
                Procitana = redni++ >= 2
            });
        }
    }

    private static byte[] UcitajSliku(string naziv)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resurs = assembly.GetManifestResourceNames().First(n => n.EndsWith("." + naziv, StringComparison.OrdinalIgnoreCase));
        using var stream = assembly.GetManifestResourceStream(resurs)!;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
