using eKafic.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Recommender;

/// <summary>
/// Aktivni (posljednji istrenirani) model preporuke u memoriji, kako se ne bi učitavao iz baze na svaki zahtjev.
/// Nakon novog treniranja keš se odmah zamjenjuje novim modelom. Registruje se kao singleton.
/// </summary>
public sealed class PreporukaModelCache
{
    private readonly SemaphoreSlim _ucitavanje = new(1, 1);
    private (int Id, MatrixFactorizationModel Model)? _aktivni;
    private bool _ucitano;

    /// <summary>Treniranja se izvršavaju jedno po jedno (ručno pokrenuto i automatsko se ne preklapaju).</summary>
    internal SemaphoreSlim Treniranje { get; } = new(1, 1);

    internal async Task<MatrixFactorizationModel?> GetAsync(EKaficContext db, CancellationToken ct)
    {
        if (_ucitano)
        {
            return _aktivni?.Model;
        }

        await _ucitavanje.WaitAsync(ct);
        try
        {
            if (!_ucitano)
            {
                var zapis = await db.PreporukeModeli.AsNoTracking()
                    .Where(m => m.Aktivan && m.Model != null)
                    .OrderByDescending(m => m.Id)
                    .Select(m => new { m.Id, m.Model, m.ProsjekOcjena })
                    .FirstOrDefaultAsync(ct);

                _aktivni = zapis == null ? null : (zapis.Id, MatrixFactorizationModel.Ucitaj(zapis.Model!, zapis.ProsjekOcjena));
                _ucitano = true;
            }

            return _aktivni?.Model;
        }
        finally
        {
            _ucitavanje.Release();
        }
    }

    internal void Postavi(int id, MatrixFactorizationModel model)
    {
        _aktivni = (id, model);
        _ucitano = true;
    }
}
