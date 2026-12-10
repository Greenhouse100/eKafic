using System.Diagnostics;
using System.Linq.Expressions;
using eKafic.Model.Constants;
using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Recommender;

/// <summary>
/// Treniranje i evaluacija Matrix Factorization modela. Svako treniranje se upisuje u historiju sa metrikama;
/// novi model postaje aktivan, a serijalizovani prethodni model se briše (ostaju samo njegove metrike).
/// </summary>
public class PreporukaModelService : IPreporukaModelService
{
    private const int DecimalaMetrika = 3;

    private readonly EKaficContext _db;
    private readonly PreporukaModelCache _cache;
    private readonly ILogger<PreporukaModelService> _logger;

    public PreporukaModelService(EKaficContext db, PreporukaModelCache cache, ILogger<PreporukaModelService> logger)
    {
        _db = db;
        _cache = cache;
        _logger = logger;
    }

    private static readonly Expression<Func<PreporukaModel, PreporukaModelResponse>> Projekcija = m => new PreporukaModelResponse
    {
        Id = m.Id,
        DatumTreniranja = m.DatumTreniranja,
        BrojKorisnika = m.BrojKorisnika,
        BrojKafica = m.BrojKafica,
        BrojInterakcija = m.BrojInterakcija,
        BrojFaktora = m.BrojFaktora,
        BrojIteracija = m.BrojIteracija,
        Rmse = m.Rmse,
        Mae = m.Mae,
        RmseProsjek = m.RmseProsjek,
        TrajanjeMs = m.TrajanjeMs,
        Aktivan = m.Aktivan,
        Pokrenuo = m.PokrenuoKorisnik != null ? m.PokrenuoKorisnik.Ime + " " + m.PokrenuoKorisnik.Prezime : "Sistem (automatski)"
    };

    public Task<PagedResult<PreporukaModelResponse>> GetPagedAsync(BaseSearchObject search, CancellationToken ct = default) =>
        _db.PreporukeModeli.AsNoTracking().OrderByDescending(m => m.Id).Select(Projekcija).ToPagedResultAsync(search, ct);

    public async Task<bool> TrebaTreniratiAsync(CancellationToken ct = default)
    {
        var posljednji = await _db.PreporukeModeli.AsNoTracking().Where(m => m.Aktivan)
            .OrderByDescending(m => m.Id).Select(m => (DateTime?)m.DatumTreniranja).FirstOrDefaultAsync(ct);
        return posljednji == null || posljednji < Vrijeme.UtcSada.AddHours(-AppConstants.PreporukeTreningIntervalSati);
    }

    public async Task<PreporukaModelResponse> TrenirajAsync(int? pokrenuoKorisnikId, CancellationToken ct = default)
    {
        await _cache.Treniranje.WaitAsync(ct);
        try
        {
            var interakcije = await InterakcijeBuilder.UcitajAsync(_db, null, ct);
            var brojKorisnika = interakcije.Select(i => i.KorisnikId).Distinct().Count();
            var brojKafica = interakcije.Select(i => i.KaficId).Distinct().Count();
            if (interakcije.Count < AppConstants.MinInterakcijaZaTrening || brojKorisnika < 2 || brojKafica < 2)
            {
                throw new BusinessException($"Za treniranje modela potrebno je najmanje {AppConstants.MinInterakcijaZaTrening} interakcija " +
                    $"od barem dva korisnika i za barem dva kafića (trenutno: {interakcije.Count} interakcija).");
            }

            var stoperica = Stopwatch.StartNew();
            var (model, evaluacija) = MatrixFactorizationModel.Treniraj(interakcije);
            stoperica.Stop();

            var stari = await _db.PreporukeModeli.Where(m => m.Aktivan).ToListAsync(ct);
            foreach (var s in stari)
            {
                s.Aktivan = false;
                s.Model = null;
            }

            var zapis = new PreporukaModel
            {
                DatumTreniranja = Vrijeme.UtcSada,
                BrojKorisnika = brojKorisnika,
                BrojKafica = brojKafica,
                BrojInterakcija = interakcije.Count,
                BrojFaktora = MatrixFactorizationModel.BrojFaktora,
                BrojIteracija = MatrixFactorizationModel.BrojIteracija,
                Rmse = Math.Round(evaluacija.Rmse, DecimalaMetrika),
                Mae = Math.Round(evaluacija.Mae, DecimalaMetrika),
                RmseProsjek = Math.Round(evaluacija.RmseProsjek, DecimalaMetrika),
                ProsjekOcjena = model.Prosjek,
                TrajanjeMs = (int)stoperica.ElapsedMilliseconds,
                Aktivan = true,
                Model = model.Serijalizuj(),
                PokrenuoKorisnikId = pokrenuoKorisnikId
            };
            _db.PreporukeModeli.Add(zapis);
            await _db.SaveChangesAsync(ct);
            _cache.Postavi(zapis.Id, model);

            _logger.LogInformation("Model preporuke #{Id} istreniran: {Interakcije} interakcija, {Korisnici} korisnika, {Kafici} kafića, " +
                "RMSE {Rmse} (prosjek {RmseProsjek}), MAE {Mae}, {Ms} ms.",
                zapis.Id, zapis.BrojInterakcija, zapis.BrojKorisnika, zapis.BrojKafica, zapis.Rmse, zapis.RmseProsjek, zapis.Mae, zapis.TrajanjeMs);

            return await _db.PreporukeModeli.AsNoTracking().Where(m => m.Id == zapis.Id).Select(Projekcija).FirstAsync(ct);
        }
        finally
        {
            _cache.Treniranje.Release();
        }
    }
}
