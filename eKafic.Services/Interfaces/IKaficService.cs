using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IKaficService
{
    Task<PagedResult<KaficListResponse>> GetPagedAsync(KaficSearchObject search, CancellationToken ct = default);
    Task<KaficDetailResponse> GetDetailAsync(int id, CancellationToken ct = default);
    Task<KaficDetailResponse> InsertAsync(KaficUpsertRequest request, CancellationToken ct = default);
    Task<KaficDetailResponse> UpdateAsync(int id, KaficUpsertRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<byte[]?> GetSlikaAsync(int id, CancellationToken ct = default);
    Task<byte[]?> GetGalerijaSlikaAsync(int kaficId, int slikaId, CancellationToken ct = default);
    Task<int> DodajGalerijaSlikuAsync(int kaficId, SlikaRequest request, CancellationToken ct = default);
    Task ObrisiGalerijaSlikuAsync(int kaficId, int slikaId, CancellationToken ct = default);
    Task<bool> ToggleOmiljeniAsync(int kaficId, CancellationToken ct = default);
    Task<PagedResult<KaficListResponse>> GetOmiljeniAsync(BaseSearchObject search, CancellationToken ct = default);
}
