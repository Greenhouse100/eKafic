using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>In-app obavijesti prijavljenog korisnika (vlasništvo se provjerava u servisu).</summary>
[Route("api/notifikacije")]
public class NotifikacijeController : ApiControllerBase
{
    private readonly INotifikacijaService _service;

    public NotifikacijeController(INotifikacijaService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<NotifikacijaResponse>> Get([FromQuery] BaseSearchObject search, CancellationToken ct) => _service.GetMojeAsync(search, ct);

    [HttpGet("broj-neprocitanih")]
    public async Task<BrojResponse> GetBrojNeprocitanih(CancellationToken ct) => new() { Broj = await _service.GetBrojNeprocitanihAsync(ct) };

    [HttpPut("{id:int}/procitano")]
    public async Task<IActionResult> OznaciProcitanu(int id, CancellationToken ct)
    {
        await _service.OznaciProcitanuAsync(id, ct);
        return NoContent();
    }

    [HttpPut("procitaj-sve")]
    public async Task<IActionResult> OznaciSve(CancellationToken ct)
    {
        await _service.OznaciSveProcitaneAsync(ct);
        return NoContent();
    }
}
