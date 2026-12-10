using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>Rezervacije; prelazi statusa i poslovna pravila su u RezervacijaStateMachine (servisni sloj).</summary>
[Route("api/rezervacije")]
public class RezervacijeController : ApiControllerBase
{
    private readonly IRezervacijaService _service;

    public RezervacijeController(IRezervacijaService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public Task<RezervacijeStranicaResponse> Get([FromQuery] RezervacijaSearchObject search, CancellationToken ct) =>
        _service.GetPagedAsync(search, ct);

    [HttpGet("moje")]
    public Task<PagedResult<RezervacijaResponse>> GetMoje([FromQuery] MojeRezervacijeSearchObject search, CancellationToken ct) =>
        _service.GetMojeAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<RezervacijaDetailResponse> GetById(int id, CancellationToken ct) => _service.GetDetailAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Korisnik)]
    public Task<RezervacijaDetailResponse> Insert([FromBody] RezervacijaInsertRequest request, CancellationToken ct) =>
        _service.InsertAsync(request, ct);

    [HttpPut("{id:int}/potvrdi")]
    [Authorize(Roles = Roles.Admin)]
    public Task<RezervacijaDetailResponse> Potvrdi(int id, CancellationToken ct) => _service.PotvrdiAsync(id, ct);

    [HttpPut("{id:int}/odbij")]
    [Authorize(Roles = Roles.Admin)]
    public Task<RezervacijaDetailResponse> Odbij(int id, [FromBody] OdbijanjeRequest request, CancellationToken ct) =>
        _service.OdbijAsync(id, request, ct);

    /// <summary>Otkazivanje: korisnik (vlasnik rezervacije) ili administrator; provjera vlasništva je u servisu.</summary>
    [HttpPut("{id:int}/otkazi")]
    public Task<RezervacijaDetailResponse> Otkazi(int id, [FromBody] OtkazivanjeRequest request, CancellationToken ct) =>
        _service.OtkaziAsync(id, request, ct);

    [HttpPut("{id:int}/zavrsi")]
    [Authorize(Roles = Roles.Admin)]
    public Task<RezervacijaDetailResponse> Zavrsi(int id, CancellationToken ct) => _service.ZavrsiAsync(id, ct);
}
