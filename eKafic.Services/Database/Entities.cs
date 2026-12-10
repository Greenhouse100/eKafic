using eKafic.Model.Enums;

namespace eKafic.Services.Database;

/// <summary>Referentni entitet koji se sastoji samo od Id i naziva.</summary>
public interface INazivEntity
{
    int Id { get; set; }
    string Naziv { get; set; }
}

// ======================= Referentne tabele =======================

public class Drzava : INazivEntity
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public ICollection<Grad> Gradovi { get; set; } = new List<Grad>();
}

public class Grad
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public int DrzavaId { get; set; }
    public Drzava Drzava { get; set; } = null!;
}

public class Zona : INazivEntity
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

public class OblikStola : INazivEntity
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

public class Pogodnost : INazivEntity
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

public class RazlogOtkazivanja : INazivEntity
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

public class Uloga
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

public class KorisnikUloga
{
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public int UlogaId { get; set; }
    public Uloga Uloga { get; set; } = null!;
}

public class KaficPogodnost
{
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public int PogodnostId { get; set; }
    public Pogodnost Pogodnost { get; set; } = null!;
}

// ======================= Glavne tabele =======================

public class Korisnik
{
    public int Id { get; set; }
    public string Ime { get; set; } = string.Empty;
    public string Prezime { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string KorisnickoIme { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string LozinkaHash { get; set; } = string.Empty;
    public string LozinkaSalt { get; set; } = string.Empty;
    public byte[]? Slika { get; set; }
    public int? GradId { get; set; }
    public Grad? Grad { get; set; }
    public bool Aktivan { get; set; } = true;
    public DateTime DatumRegistracije { get; set; }
    public string? ResetKodHash { get; set; }
    public DateTime? ResetKodIstice { get; set; }

    /// <summary>Kafić u kojem korisnik radi (samo za ulogu Radnik).</summary>
    public int? KaficId { get; set; }
    public Kafic? Kafic { get; set; }

    public ICollection<KorisnikUloga> Uloge { get; set; } = new List<KorisnikUloga>();
    public ICollection<Rezervacija> Rezervacije { get; set; } = new List<Rezervacija>();
}

public class Kafic
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public string? Opis { get; set; }
    public string Adresa { get; set; } = string.Empty;
    public int GradId { get; set; }
    public Grad Grad { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Telefon { get; set; } = string.Empty;
    public string? Email { get; set; }
    public byte[]? Slika { get; set; }
    public bool Aktivan { get; set; } = true;
    public DateTime DatumKreiranja { get; set; }

    public ICollection<KaficPogodnost> Pogodnosti { get; set; } = new List<KaficPogodnost>();
    public ICollection<RadnoVrijeme> RadnoVrijeme { get; set; } = new List<RadnoVrijeme>();
    public ICollection<Sto> Stolovi { get; set; } = new List<Sto>();
    public ICollection<KaficSlika> Galerija { get; set; } = new List<KaficSlika>();
    public ICollection<Recenzija> Recenzije { get; set; } = new List<Recenzija>();
}

public class KaficSlika
{
    public int Id { get; set; }
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public byte[] Slika { get; set; } = Array.Empty<byte>();
    public DateTime DatumDodavanja { get; set; }
}

public class RadnoVrijeme
{
    public int Id { get; set; }
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;

    /// <summary>1 = ponedjeljak ... 7 = nedjelja.</summary>
    public int DanUSedmici { get; set; }
    public int OtvaraMinuta { get; set; }
    public int ZatvaraMinuta { get; set; }
    public bool Zatvoreno { get; set; }
}

public class Sto
{
    public int Id { get; set; }
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public int ZonaId { get; set; }
    public Zona Zona { get; set; } = null!;
    public int OblikStolaId { get; set; }
    public OblikStola OblikStola { get; set; } = null!;
    public string Oznaka { get; set; } = string.Empty;
    public int BrojMjesta { get; set; }
    public double PozicijaX { get; set; }
    public double PozicijaY { get; set; }
    public bool Aktivan { get; set; } = true;

    /// <summary>Radnik je označio da je sto trenutno zauzet (gosti bez rezervacije).</summary>
    public bool TrenutnoZauzet { get; set; }
    public DateTime? ZauzetOd { get; set; }

    public ICollection<Rezervacija> Rezervacije { get; set; } = new List<Rezervacija>();
    public ICollection<ZauzetostStola> EvidencijaZauzetosti { get; set; } = new List<ZauzetostStola>();
}

/// <summary>
/// Evidencija promjena zauzetosti stola koje unosi radnik (zauzet / slobodan). Koristi se za
/// prikaz trenutno slobodnih stolova i za analizu gužve kafića po danima i satima.
/// </summary>
public class ZauzetostStola
{
    public int Id { get; set; }
    public int StoId { get; set; }
    public Sto Sto { get; set; } = null!;
    public bool Zauzet { get; set; }
    public DateTime Datum { get; set; }
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
}

public class Rezervacija
{
    public int Id { get; set; }
    public string Sifra { get; set; } = string.Empty;
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public int StoId { get; set; }
    public Sto Sto { get; set; } = null!;
    public DateTime Pocetak { get; set; }
    public DateTime Kraj { get; set; }
    public int BrojOsoba { get; set; }
    public string? Napomena { get; set; }
    public StatusRezervacije Status { get; set; }
    public DateTime DatumKreiranja { get; set; }
    public string? RazlogOdbijanja { get; set; }
    public int? RazlogOtkazivanjaId { get; set; }
    public RazlogOtkazivanja? RazlogOtkazivanja { get; set; }
    public bool PodsjetnikPoslan { get; set; }

    public ICollection<RezervacijaHistorija> Historija { get; set; } = new List<RezervacijaHistorija>();
    public Recenzija? Recenzija { get; set; }
}

/// <summary>Audit trag promjena statusa rezervacije.</summary>
public class RezervacijaHistorija
{
    public int Id { get; set; }
    public int RezervacijaId { get; set; }
    public Rezervacija Rezervacija { get; set; } = null!;
    public StatusRezervacije? StariStatus { get; set; }
    public StatusRezervacije NoviStatus { get; set; }
    /// <summary>Null znači da je promjenu izvršio sistem (npr. automatsko odbijanje isteklog zahtjeva).</summary>
    public int? IzvrsioKorisnikId { get; set; }
    public Korisnik? IzvrsioKorisnik { get; set; }
    public DateTime Datum { get; set; }
    public string? Napomena { get; set; }
}

public class Recenzija
{
    public int Id { get; set; }
    public int RezervacijaId { get; set; }
    public Rezervacija Rezervacija { get; set; } = null!;
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public int Ocjena { get; set; }
    public int OcjenaUsluga { get; set; }
    public int OcjenaAtmosfera { get; set; }
    public string? Komentar { get; set; }
    public DateTime Datum { get; set; }
}

public class OmiljeniKafic
{
    public int Id { get; set; }
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public DateTime DatumDodavanja { get; set; }
}

/// <summary>Historija pregleda kafića (signal za sistem preporuke).</summary>
public class PregledKafica
{
    public int Id { get; set; }
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public int KaficId { get; set; }
    public Kafic Kafic { get; set; } = null!;
    public DateTime Datum { get; set; }
}

public class Notifikacija
{
    public int Id { get; set; }
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public string Naslov { get; set; } = string.Empty;
    public string Tekst { get; set; } = string.Empty;
    public DateTime Datum { get; set; }
    public bool Procitana { get; set; }
    public int? RezervacijaId { get; set; }
    public Rezervacija? Rezervacija { get; set; }
}

/// <summary>
/// Istrenirani model sistema preporuke (Matrix Factorization) sa metrikama evaluacije.
/// Čuva se historija svih treniranja; serijalizovani model se zadržava samo za aktivni (posljednji) model.
/// </summary>
public class PreporukaModel
{
    public int Id { get; set; }
    public DateTime DatumTreniranja { get; set; }
    public int BrojKorisnika { get; set; }
    public int BrojKafica { get; set; }
    public int BrojInterakcija { get; set; }
    public int BrojFaktora { get; set; }
    public int BrojIteracija { get; set; }

    /// <summary>Greška predviđanja na testnom skupu (20 % interakcija koje model nije vidio pri treniranju).</summary>
    public double Rmse { get; set; }
    public double Mae { get; set; }

    /// <summary>RMSE osnovnog predviđanja (prosječna ocjena) na istom testnom skupu, radi poređenja sa modelom.</summary>
    public double RmseProsjek { get; set; }

    /// <summary>Prosječna ocjena interakcija (μ) iz kojih je model učio; dodaje se svakom predviđanju modela.</summary>
    public double ProsjekOcjena { get; set; }

    public int TrajanjeMs { get; set; }
    public bool Aktivan { get; set; }
    public byte[]? Model { get; set; }

    /// <summary>Administrator koji je pokrenuo treniranje; null znači automatsko treniranje (sistem).</summary>
    public int? PokrenuoKorisnikId { get; set; }
    public Korisnik? PokrenuoKorisnik { get; set; }
}

/// <summary>JWT tokeni poništeni odjavom (logout invalidira token na serveru).</summary>
public class OpozvaniToken
{
    public int Id { get; set; }
    public string Jti { get; set; } = string.Empty;
    public int KorisnikId { get; set; }
    public Korisnik Korisnik { get; set; } = null!;
    public DateTime Istice { get; set; }
}
