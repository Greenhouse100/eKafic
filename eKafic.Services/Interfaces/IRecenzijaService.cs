using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IRecenzijaService
{
    Task<PagedResult<RecenzijaResponse>> GetPagedAsync(RecenzijaSearchObject search, CancellationToken ct = default);
    Task<RecenzijaResponse> InsertAsync(RecenzijaInsertRequest request, CancellationToken ct = default);
}
