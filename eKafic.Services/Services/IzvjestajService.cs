using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>Podaci za PDF izvještaje desktop aplikacije; agregacija se radi jednim GroupBy upitom po izvještaju.</summary>
public class IzvjestajService : IIzvjestajService
{
    private const int MaxDanaPerioda = 366;

    private readonly EKaficContext _db;

    public IzvjestajService(EKaficContext db)
    {
        _db = db;
    }

    public async Task<List<ZauzetostStavka>> GetZauzetostAsync(IzvjestajSearchObject search, CancellationToken ct = default)
    {
        var (od, doDatuma, odUtc, doUtc) = Period(search);

        var kafici = await KaficiQuery(search).Select(k => new
        {
            k.Id,
            k.Naziv,
            Grad = k.Grad.Naziv,
            BrojStolova = k.Stolovi.Count(s => s.Aktivan),
            RadnoVrijeme = k.RadnoVrijeme.Select(r => new { r.DanUSedmici, r.OtvaraMinuta, r.ZatvaraMinuta, r.Zatvoreno }).ToList()
        }).ToListAsync(ct);

        // Jedan GroupBy upit za sve kafiće (potvrđene i završene rezervacije u periodu).
        var rezervacije = await _db.Rezervacije.AsNoTracking()
            .Where(r => r.Pocetak >= odUtc && r.Pocetak < doUtc
                && (r.Status == StatusRezervacije.Potvrdjena || r.Status == StatusRezervacije.Zavrsena))
            .GroupBy(r => r.Sto.KaficId)
            .Select(g => new
            {
                KaficId = g.Key,
                Broj = g.Count(),
                Gostiju = g.Sum(r => r.BrojOsoba),
                ProsjekOsoba = g.Average(r => (double)r.BrojOsoba),
                Minuta = g.Sum(r => EF.Functions.DateDiffMinute(r.Pocetak, r.Kraj))
            }).ToDictionaryAsync(x => x.KaficId, ct);

        // Gosti bez rezervacije: zauzeća stolova koja su evidentirali radnici (u minutama po kafiću).
        var bezRezervacije = (await ZauzetostHelper.BezRezervacijeAsync(_db, kafici.Select(k => k.Id).ToList(), odUtc, doUtc, Vrijeme.UtcSada, ct))
            .GroupBy(z => z.KaficId)
            .ToDictionary(g => g.Key, g => g.Sum(z => (z.Do - z.Od).TotalMinutes));

        var rezultat = new List<ZauzetostStavka>();
        foreach (var k in kafici)
        {
            double kapacitetMinuta = 0;
            for (var dan = od; dan < doDatuma; dan = dan.AddDays(1))
            {
                var rv = k.RadnoVrijeme.FirstOrDefault(r => r.DanUSedmici == DateHelper.DanUSedmici(dan));
                if (rv != null && !rv.Zatvoreno)
                {
                    kapacitetMinuta += (rv.ZatvaraMinuta - rv.OtvaraMinuta) * k.BrojStolova;
                }
            }

            rezervacije.TryGetValue(k.Id, out var r);
            var rezervisano = r?.Minuta ?? 0;
            var bezRezervacijeMinuta = bezRezervacije.GetValueOrDefault(k.Id);
            rezultat.Add(new ZauzetostStavka
            {
                KaficId = k.Id,
                KaficNaziv = k.Naziv,
                GradNaziv = k.Grad,
                BrojRezervacija = r?.Broj ?? 0,
                BrojGostiju = r?.Gostiju ?? 0,
                ProsjecanBrojOsoba = Math.Round(r?.ProsjekOsoba ?? 0, 1),
                RezervisanihSati = Math.Round(rezervisano / 60.0, 1),
                SatiBezRezervacije = Math.Round(bezRezervacijeMinuta / 60.0, 1),
                KapacitetSati = Math.Round(kapacitetMinuta / 60.0, 1),
                ZauzetostProcenat = kapacitetMinuta > 0
                    ? Math.Round(Math.Min(100, 100.0 * (rezervisano + bezRezervacijeMinuta) / kapacitetMinuta), 1)
                    : 0
            });
        }

        return rezultat.OrderByDescending(x => x.ZauzetostProcenat).ThenBy(x => x.KaficNaziv).ToList();
    }

    public async Task<List<StatusiStavka>> GetStatusiAsync(IzvjestajSearchObject search, CancellationToken ct = default)
    {
        var (_, _, odUtc, doUtc) = Period(search);
        var kaficIds = KaficiQuery(search).Select(k => k.Id);

        var stavke = await _db.Rezervacije.AsNoTracking()
            .Where(r => r.Pocetak >= odUtc && r.Pocetak < doUtc && kaficIds.Contains(r.Sto.KaficId))
            .GroupBy(r => new { r.Sto.KaficId, r.Sto.Kafic.Naziv })
            .Select(g => new StatusiStavka
            {
                KaficId = g.Key.KaficId,
                KaficNaziv = g.Key.Naziv,
                NaCekanju = g.Count(r => r.Status == StatusRezervacije.NaCekanju),
                Potvrdjene = g.Count(r => r.Status == StatusRezervacije.Potvrdjena),
                Odbijene = g.Count(r => r.Status == StatusRezervacije.Odbijena),
                Otkazane = g.Count(r => r.Status == StatusRezervacije.Otkazana),
                Zavrsene = g.Count(r => r.Status == StatusRezervacije.Zavrsena),
                Ukupno = g.Count()
            }).ToListAsync(ct);

        return stavke.OrderByDescending(s => s.Ukupno).ThenBy(s => s.KaficNaziv).ToList();
    }

    public async Task<List<OcjeneStavka>> GetOcjeneAsync(IzvjestajSearchObject search, CancellationToken ct = default)
    {
        var (_, _, odUtc, doUtc) = Period(search);
        var kaficIds = KaficiQuery(search).Select(k => k.Id);

        var stavke = await _db.Recenzije.AsNoTracking()
            .Where(r => r.Datum >= odUtc && r.Datum < doUtc && kaficIds.Contains(r.KaficId))
            .GroupBy(r => new { r.KaficId, r.Kafic.Naziv, Grad = r.Kafic.Grad.Naziv })
            .Select(g => new OcjeneStavka
            {
                KaficId = g.Key.KaficId,
                KaficNaziv = g.Key.Naziv,
                GradNaziv = g.Key.Grad,
                ProsjecnaOcjena = g.Average(r => (double)r.Ocjena),
                ProsjecnaUsluga = g.Average(r => (double)r.OcjenaUsluga),
                ProsjecnaAtmosfera = g.Average(r => (double)r.OcjenaAtmosfera),
                BrojRecenzija = g.Count()
            }).ToListAsync(ct);

        stavke.ForEach(s =>
        {
            s.ProsjecnaOcjena = Math.Round(s.ProsjecnaOcjena, 2);
            s.ProsjecnaUsluga = Math.Round(s.ProsjecnaUsluga, 2);
            s.ProsjecnaAtmosfera = Math.Round(s.ProsjecnaAtmosfera, 2);
        });
        return stavke.OrderByDescending(s => s.ProsjecnaOcjena).ThenByDescending(s => s.BrojRecenzija).ToList();
    }

    private IQueryable<Kafic> KaficiQuery(IzvjestajSearchObject search)
    {
        var query = _db.Kafici.AsNoTracking();
        return search.GradId.HasValue ? query.Where(k => k.GradId == search.GradId) : query;
    }

    /// <summary>Period izvještaja: lokalni kalendarski dani (za radno vrijeme) i iste granice u UTC-u (za upite).</summary>
    private static (DateTime Od, DateTime Do, DateTime OdUtc, DateTime DoUtc) Period(IzvjestajSearchObject search)
    {
        var od = search.DatumOd.Date;
        var doDatuma = search.DatumDo.Date.AddDays(1);
        if (doDatuma <= od)
        {
            throw new BusinessException("Datum „do“ mora biti jednak ili nakon datuma „od“.", nameof(IzvjestajSearchObject.DatumDo));
        }

        if ((doDatuma - od).TotalDays > MaxDanaPerioda)
        {
            throw new BusinessException("Period izvještaja može biti najviše godinu dana.", nameof(IzvjestajSearchObject.DatumDo));
        }

        return (od, doDatuma, Vrijeme.PocetakDanaUtc(od), Vrijeme.PocetakDanaUtc(doDatuma));
    }
}
