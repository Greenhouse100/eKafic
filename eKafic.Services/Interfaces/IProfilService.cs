using eKafic.Model.Requests;
using eKafic.Model.Responses;

namespace eKafic.Services.Interfaces;

public interface IProfilService
{
    Task<KorisnikResponse> GetAsync(CancellationToken ct = default);
    Task<KorisnikResponse> UpdateAsync(ProfilUpdateRequest request, CancellationToken ct = default);
    Task UpdateSlikaAsync(SlikaRequest request, CancellationToken ct = default);
    Task<byte[]?> GetSlikaAsync(int korisnikId, CancellationToken ct = default);
}
