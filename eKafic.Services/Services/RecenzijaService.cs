using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Services;

/// <summary>Recenzije posjeta; recenzija je moguća samo za vlastitu završenu rezervaciju, jednom po rezervaciji.</summary>
public class RecenzijaService : IRecenzijaService
{
    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;

    public RecenzijaService(EKaficContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public Task<PagedResult<RecenzijaResponse>> GetPagedAsync(RecenzijaSearchObject search, CancellationToken ct = default)
    {
        var query = _db.Recenzije.AsNoTracking().AsQueryable();
        if (search.KaficId.HasValue)
        {
            query = query.Where(r => r.KaficId == search.KaficId);
        }

        if (!string.IsNullOrWhiteSpace(search.Tekst))
        {
            query = query.Where(r => r.Komentar != null && r.Komentar.Contains(search.Tekst.Trim()));
        }

        return query.OrderByDescending(r => r.Datum).Select(r => new RecenzijaResponse
        {
            Id = r.Id,
            KaficId = r.KaficId,
            KaficNaziv = r.Kafic.Naziv,
            Autor = r.Korisnik.Ime + " " + r.Korisnik.Prezime.Substring(0, 1) + ".",
            Ocjena = r.Ocjena,
            OcjenaUsluga = r.OcjenaUsluga,
            OcjenaAtmosfera = r.OcjenaAtmosfera,
            Komentar = r.Komentar,
            Datum = r.Datum
        }).ToPagedResultAsync(search, ct);
    }

    public async Task<RecenzijaResponse> InsertAsync(RecenzijaInsertRequest request, CancellationToken ct = default)
    {
        var rezervacija = await _db.Rezervacije.Include(r => r.Sto).ThenInclude(s => s.Kafic).Include(r => r.Korisnik)
            .FirstOrDefaultAsync(r => r.Id == request.RezervacijaId, ct) ?? throw new NotFoundException("Rezervacija nije pronađena.");

        if (rezervacija.KorisnikId != _currentUser.KorisnikId)
        {
            throw new ForbiddenException("Recenziju može ostaviti samo korisnik koji je napravio rezervaciju.");
        }

        if (rezervacija.Status != StatusRezervacije.Zavrsena)
        {
            throw new BusinessException("Recenziju je moguće ostaviti tek nakon završene posjete.");
        }

        if (await _db.Recenzije.AnyAsync(r => r.RezervacijaId == rezervacija.Id, ct))
        {
            throw new ConflictException("Za ovu posjetu ste već ostavili recenziju.");
        }

        var recenzija = new Recenzija
        {
            RezervacijaId = rezervacija.Id,
            KorisnikId = rezervacija.KorisnikId,
            KaficId = rezervacija.Sto.KaficId,
            Ocjena = request.Ocjena,
            OcjenaUsluga = request.OcjenaUsluga,
            OcjenaAtmosfera = request.OcjenaAtmosfera,
            Komentar = string.IsNullOrWhiteSpace(request.Komentar) ? null : request.Komentar.Trim(),
            Datum = Vrijeme.UtcSada
        };
        _db.Recenzije.Add(recenzija);
        await _db.SaveChangesAsync(ct);

        return new RecenzijaResponse
        {
            Id = recenzija.Id,
            KaficId = recenzija.KaficId,
            KaficNaziv = rezervacija.Sto.Kafic.Naziv,
            Autor = $"{rezervacija.Korisnik.Ime} {rezervacija.Korisnik.Prezime[..1]}.",
            Ocjena = recenzija.Ocjena,
            OcjenaUsluga = recenzija.OcjenaUsluga,
            OcjenaAtmosfera = recenzija.OcjenaAtmosfera,
            Komentar = recenzija.Komentar,
            Datum = recenzija.Datum
        };
    }
}
