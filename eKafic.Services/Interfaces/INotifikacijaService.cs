using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface INotifikacijaService
{
    Task<PagedResult<NotifikacijaResponse>> GetMojeAsync(BaseSearchObject search, CancellationToken ct = default);
    Task<int> GetBrojNeprocitanihAsync(CancellationToken ct = default);
    Task OznaciProcitanuAsync(int id, CancellationToken ct = default);
    Task OznaciSveProcitaneAsync(CancellationToken ct = default);
}
