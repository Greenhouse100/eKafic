using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IStoService
{
    Task<PagedResult<StoResponse>> GetPagedAsync(StoSearchObject search, CancellationToken ct = default);
    Task<StoResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<StoResponse> InsertAsync(StoUpsertRequest request, CancellationToken ct = default);
    Task<StoResponse> UpdateAsync(int id, StoUpsertRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<PagedResult<StoDostupnostResponse>> GetDostupnostAsync(StoDostupnostSearchObject search, CancellationToken ct = default);
    Task<StoResponse> PromijeniZauzetostAsync(int id, ZauzetostRequest request, CancellationToken ct = default);
}
