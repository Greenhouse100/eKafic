using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/kafici")]
public class KaficiController : ApiControllerBase
{
    private readonly IKaficService _service;
    private readonly IKaficAnalizaService _analizaService;

    public KaficiController(IKaficService service, IKaficAnalizaService analizaService)
    {
        _service = service;
        _analizaService = analizaService;
    }

    [HttpGet]
    public Task<PagedResult<KaficListResponse>> Get([FromQuery] KaficSearchObject search, CancellationToken ct) => _service.GetPagedAsync(search, ct);

    [HttpGet("{id:int}")]
    public Task<KaficDetailResponse> GetById(int id, CancellationToken ct) => _service.GetDetailAsync(id, ct);

    /// <summary>Analiza gužve: kada je u kafiću obično najviše, a kada najmanje ljudi (po danima i satima).</summary>
    [HttpGet("{id:int}/guzva")]
    public Task<KaficGuzvaResponse> GetGuzva(int id, CancellationToken ct) => _analizaService.GetGuzvaAsync(id, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public Task<KaficDetailResponse> Insert([FromBody] KaficUpsertRequest request, CancellationToken ct) => _service.InsertAsync(request, ct);

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<KaficDetailResponse> Update(int id, [FromBody] KaficUpsertRequest request, CancellationToken ct) => _service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/slika")]
    [Produces("image/jpeg", "image/png")]
    public async Task<IActionResult> GetSlika(int id, CancellationToken ct) => Slika(await _service.GetSlikaAsync(id, ct));

    [HttpGet("{id:int}/galerija/{slikaId:int}")]
    [Produces("image/jpeg", "image/png")]
    public async Task<IActionResult> GetGalerijaSlika(int id, int slikaId, CancellationToken ct) =>
        Slika(await _service.GetGalerijaSlikaAsync(id, slikaId, ct));

    [HttpPost("{id:int}/galerija")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IdResponse> DodajGalerijaSliku(int id, [FromBody] SlikaRequest request, CancellationToken ct) =>
        new() { Id = await _service.DodajGalerijaSlikuAsync(id, request, ct) };

    [HttpDelete("{id:int}/galerija/{slikaId:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> ObrisiGalerijaSliku(int id, int slikaId, CancellationToken ct)
    {
        await _service.ObrisiGalerijaSlikuAsync(id, slikaId, ct);
        return NoContent();
    }

    /// <summary>Dodaje kafić u omiljene ili ga uklanja; vraća novo stanje.</summary>
    [HttpPost("{id:int}/omiljeni")]
    [Authorize(Roles = Roles.Korisnik)]
    public async Task<OmiljeniResponse> ToggleOmiljeni(int id, CancellationToken ct) =>
        new() { JeOmiljeni = await _service.ToggleOmiljeniAsync(id, ct) };

    [HttpGet("omiljeni")]
    [Authorize(Roles = Roles.Korisnik)]
    public Task<PagedResult<KaficListResponse>> GetOmiljeni([FromQuery] BaseSearchObject search, CancellationToken ct) =>
        _service.GetOmiljeniAsync(search, ct);

    private IActionResult Slika(byte[]? slika) =>
        slika == null ? NotFound() : File(slika, ImageHelper.GetMimeType(slika) ?? "application/octet-stream");
}
