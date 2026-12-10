using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/gradovi")]
public class GradoviController : ApiControllerBase
{
    private readonly IGradService _service;

    public GradoviController(IGradService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<GradResponse>> Get([FromQuery] GradSearchObject search, CancellationToken ct) => _service.GetPagedAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<GradResponse> GetById(int id, CancellationToken ct) => _service.GetByIdAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public Task<GradResponse> Insert([FromBody] GradRequest request, CancellationToken ct) => _service.InsertAsync(request, ct);

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<GradResponse> Update(int id, [FromBody] GradRequest request, CancellationToken ct) => _service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
