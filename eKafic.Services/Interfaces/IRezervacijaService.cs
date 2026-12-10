using eKafic.Model.Requests;
using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IRezervacijaService
{
    Task<RezervacijeStranicaResponse> GetPagedAsync(RezervacijaSearchObject search, CancellationToken ct = default);
    Task<PagedResult<RezervacijaResponse>> GetMojeAsync(MojeRezervacijeSearchObject search, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> GetDetailAsync(int id, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> InsertAsync(RezervacijaInsertRequest request, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> PotvrdiAsync(int id, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> OdbijAsync(int id, OdbijanjeRequest request, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> OtkaziAsync(int id, OtkazivanjeRequest request, CancellationToken ct = default);
    Task<RezervacijaDetailResponse> ZavrsiAsync(int id, CancellationToken ct = default);
}
