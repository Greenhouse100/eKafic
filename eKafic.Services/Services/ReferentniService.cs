using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>
/// Zajednički CRUD za referentne tabele koje imaju samo naziv (države, zone, oblici stola, pogodnosti,
/// razlozi otkazivanja). Svaka podklasa definiše gdje se podatak koristi, kako bi brisanje korištenih
/// zapisa bilo onemogućeno uz jasnu poruku.
/// </summary>
public abstract class ReferentniService<TEntity> : IReferentniService<TEntity> where TEntity : class, INazivEntity, new()
{
    protected readonly EKaficContext Db;

    protected ReferentniService(EKaficContext db)
    {
        Db = db;
    }

    /// <summary>Naziv podatka u jednini, npr. "Zona".</summary>
    protected abstract string Naziv { get; }

    /// <summary>Opis zapisa koji koriste podatak, u genitivu množine, npr. "stolova".</summary>
    protected abstract string OpisKoristenja { get; }

    /// <summary>Strani ključevi svih zapisa koji koriste ovaj referentni podatak.</summary>
    protected abstract IQueryable<int> KoristenjeIds();

    public async Task<PagedResult<ReferentniPodatakResponse>> GetPagedAsync(BaseSearchObject search, CancellationToken ct = default)
    {
        var query = Db.Set<TEntity>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            query = query.Where(x => x.Naziv.Contains(search.Tekst.Trim()));
        }

        var sortirano = search.NajnovijiPrvo ? query.OrderByDescending(x => x.Id) : query.OrderBy(x => x.Naziv);
        var page = await sortirano
            .Select(x => new ReferentniPodatakResponse { Id = x.Id, Naziv = x.Naziv })
            .ToPagedResultAsync(search, ct);

        var brojevi = await BrojKoristenjaAsync(page.Items.Select(x => x.Id).ToList(), ct);
        page.Items.ForEach(x => x.BrojKoristenja = brojevi.GetValueOrDefault(x.Id));
        return page;
    }

    public async Task<ReferentniPodatakResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await Db.Set<TEntity>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"{Naziv} nije pronađen(a).");

        var brojevi = await BrojKoristenjaAsync(new List<int> { id }, ct);
        return new ReferentniPodatakResponse { Id = entity.Id, Naziv = entity.Naziv, BrojKoristenja = brojevi.GetValueOrDefault(id) };
    }

    public async Task<ReferentniPodatakResponse> InsertAsync(ReferentniPodatakRequest request, CancellationToken ct = default)
    {
        var naziv = request.Naziv.Trim();
        await ProvjeriDuplikatAsync(naziv, null, ct);

        var entity = new TEntity { Naziv = naziv };
        Db.Set<TEntity>().Add(entity);
        await Db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<ReferentniPodatakResponse> UpdateAsync(int id, ReferentniPodatakRequest request, CancellationToken ct = default)
    {
        var entity = await Db.Set<TEntity>().FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"{Naziv} nije pronađen(a).");

        var naziv = request.Naziv.Trim();
        await ProvjeriDuplikatAsync(naziv, id, ct);
        entity.Naziv = naziv;
        await Db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await Db.Set<TEntity>().FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"{Naziv} nije pronađen(a).");

        var broj = await KoristenjeIds().CountAsync(x => x == id, ct);
        if (broj > 0)
        {
            throw new BusinessException($"{Naziv} „{entity.Naziv}“ se ne može obrisati jer je koristi {broj} {OpisKoristenja}.");
        }

        Db.Set<TEntity>().Remove(entity);
        await Db.SaveChangesAsync(ct);
    }

    private async Task ProvjeriDuplikatAsync(string naziv, int? id, CancellationToken ct)
    {
        if (await Db.Set<TEntity>().AnyAsync(x => x.Naziv == naziv && x.Id != id, ct))
        {
            throw new ConflictException($"{Naziv} sa nazivom „{naziv}“ već postoji.", nameof(ReferentniPodatakRequest.Naziv));
        }
    }

    private async Task<Dictionary<int, int>> BrojKoristenjaAsync(List<int> ids, CancellationToken ct) =>
        await KoristenjeIds()
            .Where(x => ids.Contains(x))
            .GroupBy(x => x)
            .Select(g => new { g.Key, Broj = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Broj, ct);
}
