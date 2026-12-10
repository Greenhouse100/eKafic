using eKafic.Model.Enums;
using eKafic.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Recommender;

/// <summary>Ocjena koju korisnik daje kafiću (1–5), izvedena iz njegovog ponašanja; jedan red matrice korisnik–kafić.</summary>
internal sealed record Interakcija(int KorisnikId, int KaficId, float Ocjena);

/// <summary>
/// Pretvara ponašanje korisnika u ocjenu korisnik–kafić (1–5) koju uči Matrix Factorization model.
/// <list type="bullet">
/// <item>Sa recenzijom (eksplicitna ocjena): 0,6·ukupna + 0,2·usluga + 0,2·atmosfera (prosjek recenzija za taj kafić),
/// uz +0,5 ako je kafić u omiljenima.</item>
/// <item>Bez recenzije (implicitna ocjena): 3 + 0,5 za prvu posjetu + 0,25 za svaku sljedeću (najviše +0,5)
/// + 1,5 ako je kafić u omiljenima + 0,25 po pregledu detalja kafića (najviše +0,5).</item>
/// </list>
/// Skala implicitne ocjene je postavljena u odnosu na prosječnu ocjenu (oko 3,5–4): sam pregled je blizu neutralnog
/// (3,25–3,5), posjeta je umjeren pozitivan signal (3,5–4), a omiljeni kafić jak pozitivan signal (najmanje 4,5).
/// Model uči odstupanja od prosjeka, pa signal ispod prosjeka znači „sviđa mu se manje od drugih“ – zato omiljeni
/// kafić bez posjete ne smije dobiti ocjenu ispod prosjeka.
/// Posjeta je potvrđena ili završena rezervacija; otkazane i odbijene rezervacije se ne računaju. Ocjena se ograničava na 1–5.
/// </summary>
internal static class InterakcijeBuilder
{
    internal const double UdioUkupna = 0.6;
    internal const double UdioUsluga = 0.2;
    internal const double UdioAtmosfera = 0.2;
    internal const double OmiljeniUzRecenziju = 0.5;

    internal const double BaznaImplicitna = 3.0;
    internal const double PrvaPosjeta = 0.5;
    internal const double SljedecaPosjeta = 0.25;
    internal const double MaxSljedecihPosjeta = 0.5;
    internal const double OmiljeniBezRecenzije = 1.5;
    internal const double Pregled = 0.25;
    internal const double MaxPregleda = 0.5;

    internal const double MinOcjena = 1.0;
    internal const double MaxOcjena = 5.0;

    private sealed class Signali
    {
        public double? Recenzija { get; set; }
        public int Posjete { get; set; }
        public bool Omiljeni { get; set; }
        public int Pregledi { get; set; }
    }

    /// <summary>Interakcije svih korisnika (za treniranje) ili samo jednog korisnika (za objašnjenje preporuke).</summary>
    public static async Task<List<Interakcija>> UcitajAsync(EKaficContext db, int? korisnikId, CancellationToken ct)
    {
        var rezervacije = db.Rezervacije.AsNoTracking()
            .Where(r => r.Status == StatusRezervacije.Potvrdjena || r.Status == StatusRezervacije.Zavrsena);
        var recenzije = db.Recenzije.AsNoTracking();
        var omiljeni = db.OmiljeniKafici.AsNoTracking();
        var pregledi = db.PreglediKafica.AsNoTracking();

        if (korisnikId.HasValue)
        {
            rezervacije = rezervacije.Where(r => r.KorisnikId == korisnikId);
            recenzije = recenzije.Where(r => r.KorisnikId == korisnikId);
            omiljeni = omiljeni.Where(o => o.KorisnikId == korisnikId);
            pregledi = pregledi.Where(p => p.KorisnikId == korisnikId);
        }

        var posjete = await rezervacije.GroupBy(r => new { r.KorisnikId, r.Sto.KaficId })
            .Select(g => new { g.Key.KorisnikId, g.Key.KaficId, Broj = g.Count() }).ToListAsync(ct);

        var ocjene = await recenzije.GroupBy(r => new { r.KorisnikId, r.KaficId })
            .Select(g => new
            {
                g.Key.KorisnikId,
                g.Key.KaficId,
                Ocjena = g.Average(r => UdioUkupna * r.Ocjena + UdioUsluga * r.OcjenaUsluga + UdioAtmosfera * r.OcjenaAtmosfera)
            }).ToListAsync(ct);

        var omiljeniParovi = await omiljeni.Select(o => new { o.KorisnikId, o.KaficId }).ToListAsync(ct);

        var brojPregleda = await pregledi.GroupBy(p => new { p.KorisnikId, p.KaficId })
            .Select(g => new { g.Key.KorisnikId, g.Key.KaficId, Broj = g.Count() }).ToListAsync(ct);

        var signali = new Dictionary<(int Korisnik, int Kafic), Signali>();
        Signali Za(int korisnik, int kafic)
        {
            if (!signali.TryGetValue((korisnik, kafic), out var s))
            {
                s = new Signali();
                signali[(korisnik, kafic)] = s;
            }
            return s;
        }

        posjete.ForEach(p => Za(p.KorisnikId, p.KaficId).Posjete = p.Broj);
        ocjene.ForEach(o => Za(o.KorisnikId, o.KaficId).Recenzija = o.Ocjena);
        omiljeniParovi.ForEach(o => Za(o.KorisnikId, o.KaficId).Omiljeni = true);
        brojPregleda.ForEach(p => Za(p.KorisnikId, p.KaficId).Pregledi = p.Broj);

        return signali.Select(x => new Interakcija(x.Key.Korisnik, x.Key.Kafic, (float)Ocjena(x.Value))).ToList();
    }

    private static double Ocjena(Signali s)
    {
        double ocjena;
        if (s.Recenzija.HasValue)
        {
            ocjena = s.Recenzija.Value + (s.Omiljeni ? OmiljeniUzRecenziju : 0);
        }
        else
        {
            ocjena = BaznaImplicitna
                + (s.Posjete > 0 ? PrvaPosjeta + Math.Min(MaxSljedecihPosjeta, SljedecaPosjeta * (s.Posjete - 1)) : 0)
                + (s.Omiljeni ? OmiljeniBezRecenzije : 0)
                + Math.Min(MaxPregleda, Pregled * s.Pregledi);
        }

        return Math.Clamp(ocjena, MinOcjena, MaxOcjena);
    }
}
