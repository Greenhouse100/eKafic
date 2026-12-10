using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;
using eKafic.Services.Database;

namespace eKafic.Services.Interfaces;

public interface IReferentniService<TEntity> where TEntity : class, INazivEntity, new()
{
    Task<PagedResult<ReferentniPodatakResponse>> GetPagedAsync(BaseSearchObject search, CancellationToken ct = default);
    Task<ReferentniPodatakResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ReferentniPodatakResponse> InsertAsync(ReferentniPodatakRequest request, CancellationToken ct = default);
    Task<ReferentniPodatakResponse> UpdateAsync(int id, ReferentniPodatakRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
