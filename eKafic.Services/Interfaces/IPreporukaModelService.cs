using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

/// <summary>Upravljanje modelom sistema preporuke: treniranje, evaluacija i historija modela.</summary>
public interface IPreporukaModelService
{
    Task<PagedResult<PreporukaModelResponse>> GetPagedAsync(BaseSearchObject search, CancellationToken ct = default);

    /// <summary>Trenira novi model na trenutnim interakcijama; null znači automatsko treniranje (sistem).</summary>
    Task<PreporukaModelResponse> TrenirajAsync(int? pokrenuoKorisnikId, CancellationToken ct = default);

    /// <summary>true ako aktivnog modela nema ili je stariji od AppConstants.PreporukeTreningIntervalSati.</summary>
    Task<bool> TrebaTreniratiAsync(CancellationToken ct = default);
}
