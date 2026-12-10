using eKafic.Model.Constants;
using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

[Route("api/korisnici")]
public class KorisniciController : ApiControllerBase
{
    private readonly IKorisnikService _service;
    private readonly IProfilService _profilService;

    public KorisniciController(IKorisnikService service, IProfilService profilService)
    {
        _service = service;
        _profilService = profilService;
    }

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public Task<PagedResult<KorisnikResponse>> Get([FromQuery] KorisnikSearchObject search, CancellationToken ct) => _service.GetPagedAsync(search, ct);

    [HttpGet("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<KorisnikResponse> GetById(int id, CancellationToken ct) => _service.GetByIdAsync(id, ct);

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public Task<KorisnikResponse> Update(int id, [FromBody] KorisnikAdminUpdateRequest request, CancellationToken ct) =>
        _service.UpdateAsync(id, request, ct);

    /// <summary>Slika korisnika; ownership provjera je u servisu (vlastita slika ili administrator).</summary>
    [HttpGet("{id:int}/slika")]
    [Produces("image/jpeg", "image/png")]
    public async Task<IActionResult> GetSlika(int id, CancellationToken ct)
    {
        var slika = await _profilService.GetSlikaAsync(id, ct);
        return slika == null ? NotFound() : File(slika, ImageHelper.GetMimeType(slika) ?? "application/octet-stream");
    }
}
