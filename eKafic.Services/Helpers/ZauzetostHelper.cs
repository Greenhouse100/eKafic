using eKafic.Model.Constants;
using eKafic.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Helpers;

/// <summary>
/// Zauzeća stolova koja evidentiraju radnici (gosti bez rezervacije). Iz zapisa zauzet → slobodan pravi intervale;
/// zauzeće koje nije zatvoreno računa se do sada, a najduže AppConstants.MaxZauzeceBezRezervacijeMinuta.
/// Koriste ga analiza gužve i izvještaj o zauzetosti kafića.
/// </summary>
public static class ZauzetostHelper
{
    public sealed record Zauzece(int KaficId, DateTime Od, DateTime Do);

    /// <summary>Intervali zauzetosti (UTC) za navedene kafiće, ograničeni na period [od, doDatuma).</summary>
    public static async Task<List<Zauzece>> BezRezervacijeAsync(EKaficContext db, IReadOnlyCollection<int> kaficIds,
        DateTime od, DateTime doDatuma, DateTime sada, CancellationToken ct)
    {
        var maxTrajanje = TimeSpan.FromMinutes(AppConstants.MaxZauzeceBezRezervacijeMinuta);
        var zapisi = await db.ZauzetostiStolova.AsNoTracking()
            .Where(z => kaficIds.Contains(z.Sto.KaficId) && z.Datum >= od - maxTrajanje && z.Datum < doDatuma)
            .OrderBy(z => z.StoId).ThenBy(z => z.Datum).ThenBy(z => z.Id)
            .Select(z => new { z.StoId, z.Sto.KaficId, z.Zauzet, z.Datum })
            .ToListAsync(ct);

        var intervali = new List<Zauzece>();
        foreach (var sto in zapisi.GroupBy(z => (z.StoId, z.KaficId)))
        {
            DateTime? zauzetOd = null;
            foreach (var z in sto)
            {
                if (z.Zauzet)
                {
                    zauzetOd ??= z.Datum;
                }
                else if (zauzetOd != null)
                {
                    intervali.Add(new Zauzece(sto.Key.KaficId, zauzetOd.Value, Min(z.Datum, zauzetOd.Value + maxTrajanje)));
                    zauzetOd = null;
                }
            }

            if (zauzetOd != null)
            {
                intervali.Add(new Zauzece(sto.Key.KaficId, zauzetOd.Value, Min(sada, zauzetOd.Value + maxTrajanje)));
            }
        }

        return intervali
            .Select(i => i with { Od = i.Od < od ? od : i.Od, Do = Min(i.Do, doDatuma) })
            .Where(i => i.Do > i.Od)
            .ToList();
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
