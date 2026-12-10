using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/stolovi")]
public class StoloviController : ApiControllerBase
{
    private readonly IStoService _service;

    public StoloviController(IStoService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<StoResponse>> Get([FromQuery] StoSearchObject search, CancellationToken ct) => _service.GetPagedAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<StoResponse> GetById(int id, CancellationToken ct) => _service.GetByIdAsync(id, ct);

    /// <summary>Status stolova kafića za odabrani termin i broj osoba (za prikaz rasporeda pri rezervaciji).</summary>
    [HttpGet("dostupnost")]
    public Task<PagedResult<StoDostupnostResponse>> GetDostupnost([FromQuery] StoDostupnostSearchObject search, CancellationToken ct) =>
        _service.GetDostupnostAsync(search, ct);

    // Administrator uređuje stolove svih kafića, a radnik samo svog kafića (provjera je u servisu).
    [HttpPost]
    [Authorize(Roles = Roles.AdminIliRadnik)]
    public Task<StoResponse> Insert([FromBody] StoUpsertRequest request, CancellationToken ct) => _service.InsertAsync(request, ct);

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.AdminIliRadnik)]
    public Task<StoResponse> Update(int id, [FromBody] StoUpsertRequest request, CancellationToken ct) => _service.UpdateAsync(id, request, ct);

    /// <summary>Radnik označava sto zauzetim (gosti bez rezervacije) ili slobodnim.</summary>
    [HttpPut("{id:int}/zauzetost")]
    [Authorize(Roles = Roles.AdminIliRadnik)]
    public Task<StoResponse> PromijeniZauzetost(int id, [FromBody] ZauzetostRequest request, CancellationToken ct) =>
        _service.PromijeniZauzetostAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.AdminIliRadnik)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
