using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>
/// Analiza gužve kafića: za svaki dan u sedmici i svaki sat radnog vremena računa prosječnu popunjenost
/// stolova u zadnjih nekoliko sedmica. Ulazni podaci su potvrđene i završene rezervacije te zauzetost
/// stolova koju unose radnici (gosti bez rezervacije).
/// </summary>
public class KaficAnalizaService : IKaficAnalizaService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public KaficAnalizaService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<KaficGuzvaResponse> GetGuzvaAsync(int kaficId, CancellationToken ct = default)
    {
        var kafic = await _db.Kafici.AsNoTracking().Where(k => k.Id == kaficId)
            .Select(k => new
            {
                k.Aktivan,
                BrojStolova = k.Stolovi.Count(s => s.Aktivan),
                RadnoVrijeme = k.RadnoVrijeme.Select(r => new { r.DanUSedmici, r.OtvaraMinuta, r.ZatvaraMinuta, r.Zatvoreno }).ToList()
            }).FirstOrDefaultAsync(ct);

        if (kafic == null || (!kafic.Aktivan && !_currentUser.IsAdmin))
        {
            throw new NotFoundException("Kafić nije pronađen.");
        }

        var sedmica = AppConstants.AnalizaGuzveSedmica;
        var sada = Vrijeme.UtcSada;
        var od = sada.AddDays(-7 * sedmica);

        // Zauzeti intervali (UTC): rezervacije + zauzeća koja su evidentirali radnici.
        var intervali = await _db.Rezervacije.AsNoTracking()
            .Where(r => r.Sto.KaficId == kaficId && r.Pocetak >= od && r.Pocetak < sada
                && (r.Status == StatusRezervacije.Potvrdjena || r.Status == StatusRezervacije.Zavrsena))
            .Select(r => new Interval(r.Pocetak, r.Kraj))
            .ToListAsync(ct);
        intervali.AddRange((await ZauzetostHelper.BezRezervacijeAsync(_db, new[] { kaficId }, od, sada, sada, ct))
            .Select(z => new Interval(z.Od, z.Do)));

        // Minute zauzetosti po (dan u sedmici, sat) u lokalnom vremenu kafića.
        var minute = new double[8, 24];
        foreach (var interval in intervali)
        {
            var pocetak = Vrijeme.ULokalno(interval.Od < od ? od : interval.Od);
            var kraj = Vrijeme.ULokalno(interval.Do > sada ? sada : interval.Do);
            for (var t = pocetak; t < kraj;)
            {
                var krajSata = new DateTime(t.Year, t.Month, t.Day, t.Hour, 0, 0, t.Kind).AddHours(1);
                var granica = krajSata < kraj ? krajSata : kraj;
                minute[DateHelper.DanUSedmici(t), t.Hour] += (granica - t).TotalMinutes;
                t = granica;
            }
        }

        var kapacitetSata = Math.Max(1, kafic.BrojStolova) * 60.0 * sedmica;
        var odgovor = new KaficGuzvaResponse { BrojSedmica = sedmica, ImaPodataka = intervali.Count > 0 };
        var otvoreniSati = new List<(int Dan, int Sat, int Procenat)>();

        for (var dan = 1; dan <= 7; dan++)
        {
            var rv = kafic.RadnoVrijeme.FirstOrDefault(r => r.DanUSedmici == dan);
            var stavka = new GuzvaDanResponse { DanUSedmici = dan, Zatvoreno = rv == null || rv.Zatvoreno };
            if (rv != null && !rv.Zatvoreno)
            {
                for (var sat = rv.OtvaraMinuta / 60; sat * 60 < rv.ZatvaraMinuta && sat < 24; sat++)
                {
                    var procenat = (int)Math.Round(Math.Min(100, 100 * minute[dan, sat] / kapacitetSata));
                    stavka.Sati.Add(new GuzvaSatResponse { Sat = sat, Procenat = procenat });
                    otvoreniSati.Add((dan, sat, procenat));
                }
            }

            odgovor.Dani.Add(stavka);
        }

        if (!odgovor.ImaPodataka || otvoreniSati.Count == 0)
        {
            odgovor.NajviseGuzve = "Još nema dovoljno podataka za analizu.";
            odgovor.NajmanjeGuzve = "Još nema dovoljno podataka za analizu.";
            return odgovor;
        }

        var najvise = otvoreniSati.OrderByDescending(x => x.Procenat).ThenBy(x => x.Dan).ThenBy(x => x.Sat).First();
        var najmanje = otvoreniSati.OrderBy(x => x.Procenat).ThenBy(x => x.Dan).ThenBy(x => x.Sat).First();
        odgovor.NajviseGuzve = $"{NazivDana(najvise.Dan)} od {najvise.Sat:00}:00 do {najvise.Sat + 1:00}:00 (popunjeno oko {najvise.Procenat} %)";
        odgovor.NajmanjeGuzve = $"{NazivDana(najmanje.Dan)} od {najmanje.Sat:00}:00 do {najmanje.Sat + 1:00}:00 (popunjeno oko {najmanje.Procenat} %)";
        return odgovor;
    }

    private static string NazivDana(int dan) => dan switch
    {
        1 => "Ponedjeljak",
        2 => "Utorak",
        3 => "Srijeda",
        4 => "Četvrtak",
        5 => "Petak",
        6 => "Subota",
        _ => "Nedjelja"
    };

    private sealed record Interval(DateTime Od, DateTime Do);
}
