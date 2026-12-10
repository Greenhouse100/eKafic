using eKafic.Model.Constants;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eKafic.API.Controllers;

/// <summary>Sistem preporuke (opis algoritma: recommender-dokumentacija.md).</summary>
[Route("api/preporuke")]
public class PreporukeController : ApiControllerBase
{
    private readonly IRecommenderService _service;
    private readonly IPreporukaModelService _modelService;
    private readonly ICurrentUserService _currentUser;

    public PreporukeController(IRecommenderService service, IPreporukaModelService modelService, ICurrentUserService currentUser)
    {
        _service = service;
        _modelService = modelService;
        _currentUser = currentUser;
    }

    [HttpGet("za-mene")]
    [Authorize(Roles = Roles.Korisnik)]
    public Task<List<PreporukaResponse>> GetZaMene([FromQuery] int broj = AppConstants.DefaultBrojPreporuka, CancellationToken ct = default) =>
        _service.GetZaKorisnikaAsync(broj, ct);

    [HttpGet("slicni/{kaficId:int}")]
    public Task<List<PreporukaResponse>> GetSlicni(int kaficId, [FromQuery] int broj = AppConstants.DefaultBrojSlicnihKafica, CancellationToken ct = default) =>
        _service.GetSlicniAsync(kaficId, broj, ct);

    [HttpGet("popularno")]
    public Task<List<PreporukaResponse>> GetPopularno([FromQuery] int broj = AppConstants.DefaultBrojPreporuka, CancellationToken ct = default) =>
        _service.GetPopularnoAsync(broj, ct);

    /// <summary>Historija treniranja modela sa metrikama (najnoviji model je na vrhu).</summary>
    [HttpGet("modeli")]
    [Authorize(Roles = Roles.Admin)]
    public Task<PagedResult<PreporukaModelResponse>> GetModeli([FromQuery] BaseSearchObject search, CancellationToken ct) =>
        _modelService.GetPagedAsync(search, ct);

    /// <summary>Ručno pokretanje treniranja modela na trenutnim podacima.</summary>
    [HttpPost("modeli/treniraj")]
    [Authorize(Roles = Roles.Admin)]
    public Task<PreporukaModelResponse> Treniraj(CancellationToken ct) => _modelService.TrenirajAsync(_currentUser.KorisnikId, ct);
}
