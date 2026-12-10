using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IKorisnikService
{
    Task<PagedResult<KorisnikResponse>> GetPagedAsync(KorisnikSearchObject search, CancellationToken ct = default);
    Task<KorisnikResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<KorisnikResponse> UpdateAsync(int id, KorisnikAdminUpdateRequest request, CancellationToken ct = default);
}
