using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>
/// Zajednički CRUD kontroler za referentne podatke: čitanje je dostupno svim prijavljenim korisnicima
/// (padajuće liste), a izmjene samo administratoru.
/// </summary>
public abstract class ReferentniController<TEntity> : ApiControllerBase where TEntity : class, INazivEntity, new()
{
    private readonly IReferentniService<TEntity> _service;

    protected ReferentniController(IReferentniService<TEntity> service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<ReferentniPodatakResponse>> Get([FromQuery] BaseSearchObject search, CancellationToken ct) =>
        _service.GetPagedAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<ReferentniPodatakResponse> GetById(int id, CancellationToken ct) => _service.GetByIdAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public Task<ReferentniPodatakResponse> Insert([FromBody] ReferentniPodatakRequest request, CancellationToken ct) =>
        _service.InsertAsync(request, ct);

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<ReferentniPodatakResponse> Update(int id, [FromBody] ReferentniPodatakRequest request, CancellationToken ct) =>
        _service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
