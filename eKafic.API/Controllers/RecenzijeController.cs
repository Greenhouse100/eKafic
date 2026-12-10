using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/recenzije")]
public class RecenzijeController : ApiControllerBase
{
    private readonly IRecenzijaService _service;

    public RecenzijeController(IRecenzijaService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<PagedResult<RecenzijaResponse>> Get([FromQuery] RecenzijaSearchObject search, CancellationToken ct) => _service.GetPagedAsync(search, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Korisnik)]
    public Task<RecenzijaResponse> Insert([FromBody] RecenzijaInsertRequest request, CancellationToken ct) => _service.InsertAsync(request, ct);
}
