using System.Linq.Expressions;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>Gradovi (referentni podatak sa stranim ključem na državu).</summary>
public class GradService : IGradService
{
    private readonly EKaficContext _db;

    public GradService(EKaficContext db)
    {
        _db = db;
    }

    public Task<PagedResult<GradResponse>> GetPagedAsync(GradSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Gradovi.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            query = query.Where(g => g.Naziv.Contains(search.Tekst.Trim()));
        }

        if (search.DrzavaId.HasValue)
        {
            query = query.Where(g => g.DrzavaId == search.DrzavaId);
        }

        var sortirano = search.NajnovijiPrvo ? query.OrderByDescending(g => g.Id) : query.OrderBy(g => g.Naziv);
        return sortirano.Select(Projekcija()).ToPagedResultAsync(search, ct);
    }

    public async Task<GradResponse> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _db.Gradovi.AsNoTracking().Where(g => g.Id == id).Select(Projekcija()).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Grad nije pronađen.");

    public async Task<GradResponse> InsertAsync(GradRequest request, CancellationToken ct = default)
    {
        await ValidirajAsync(request, null, ct);
        var grad = new Grad { Naziv = request.Naziv.Trim(), DrzavaId = request.DrzavaId };
        _db.Gradovi.Add(grad);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(grad.Id, ct);
    }

    public async Task<GradResponse> UpdateAsync(int id, GradRequest request, CancellationToken ct = default)
    {
        var grad = await _db.Gradovi.FirstOrDefaultAsync(g => g.Id == id, ct) ?? throw new NotFoundException("Grad nije pronađen.");
        await ValidirajAsync(request, id, ct);
        grad.Naziv = request.Naziv.Trim();
        grad.DrzavaId = request.DrzavaId;
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var grad = await _db.Gradovi.FirstOrDefaultAsync(g => g.Id == id, ct) ?? throw new NotFoundException("Grad nije pronađen.");
        var brojKafica = await _db.Kafici.CountAsync(k => k.GradId == id, ct);
        var brojKorisnika = await _db.Korisnici.CountAsync(k => k.GradId == id, ct);
        if (brojKafica + brojKorisnika > 0)
        {
            throw new BusinessException($"Grad „{grad.Naziv}“ se ne može obrisati jer ga koristi {brojKafica} kafića i {brojKorisnika} korisnika.");
        }

        _db.Gradovi.Remove(grad);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidirajAsync(GradRequest request, int? id, CancellationToken ct)
    {
        if (!await _db.Drzave.AnyAsync(d => d.Id == request.DrzavaId, ct))
        {
            throw new BusinessException("Odabrana država ne postoji. Odaberite državu iz liste.", nameof(GradRequest.DrzavaId));
        }

        var naziv = request.Naziv.Trim();
        if (await _db.Gradovi.AnyAsync(g => g.Naziv == naziv && g.DrzavaId == request.DrzavaId && g.Id != id, ct))
        {
            throw new ConflictException($"Grad „{naziv}“ već postoji u odabranoj državi.", nameof(GradRequest.Naziv));
        }
    }

    private Expression<Func<Grad, GradResponse>> Projekcija() => g => new GradResponse
    {
        Id = g.Id,
        Naziv = g.Naziv,
        DrzavaId = g.DrzavaId,
        DrzavaNaziv = g.Drzava.Naziv,
        BrojKoristenja = _db.Kafici.Count(k => k.GradId == g.Id) + _db.Korisnici.Count(k => k.GradId == g.Id)
    };
}
