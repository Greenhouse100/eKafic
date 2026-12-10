using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>Podaci prijavljenog korisnika; korisnik se uvijek određuje iz JWT tokena.</summary>
[Route("api/profil")]
public class ProfilController : ApiControllerBase
{
    private readonly IProfilService _service;

    public ProfilController(IProfilService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<KorisnikResponse> Get(CancellationToken ct) => _service.GetAsync(ct);

    [HttpPut]
    public Task<KorisnikResponse> Update([FromBody] ProfilUpdateRequest request, CancellationToken ct) => _service.UpdateAsync(request, ct);

    [HttpPut("slika")]
    public async Task<IActionResult> UpdateSlika([FromBody] SlikaRequest request, CancellationToken ct)
    {
        await _service.UpdateSlikaAsync(request, ct);
        return NoContent();
    }
}
