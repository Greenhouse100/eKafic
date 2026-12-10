using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IGradService
{
    Task<PagedResult<GradResponse>> GetPagedAsync(GradSearchObject search, CancellationToken ct = default);
    Task<GradResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<GradResponse> InsertAsync(GradRequest request, CancellationToken ct = default);
    Task<GradResponse> UpdateAsync(int id, GradRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
