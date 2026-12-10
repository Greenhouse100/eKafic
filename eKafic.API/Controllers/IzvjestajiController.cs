using eKafic.Model.Constants;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>Podaci za PDF izvještaje u desktop aplikaciji (agregacija po kafiću, jedan GroupBy upit).</summary>
[Route("api/izvjestaji")]
[Authorize(Roles = Roles.Admin)]
public class IzvjestajiController : ApiControllerBase
{
    private readonly IIzvjestajService _service;

    public IzvjestajiController(IIzvjestajService service)
    {
        _service = service;
    }

    [HttpGet("zauzetost")]
    public Task<List<ZauzetostStavka>> GetZauzetost([FromQuery] IzvjestajSearchObject search, CancellationToken ct) => _service.GetZauzetostAsync(search, ct);

    [HttpGet("statusi")]
    public Task<List<StatusiStavka>> GetStatusi([FromQuery] IzvjestajSearchObject search, CancellationToken ct) => _service.GetStatusiAsync(search, ct);

    [HttpGet("ocjene")]
    public Task<List<OcjeneStavka>> GetOcjene([FromQuery] IzvjestajSearchObject search, CancellationToken ct) => _service.GetOcjeneAsync(search, ct);
}
