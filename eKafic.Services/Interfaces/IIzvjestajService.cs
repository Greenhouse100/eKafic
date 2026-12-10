using eKafic.Model.Responses;
using eKafic.Model.SearchObjects;

namespace eKafic.Services.Interfaces;

public interface IIzvjestajService
{
    Task<List<ZauzetostStavka>> GetZauzetostAsync(IzvjestajSearchObject search, CancellationToken ct = default);
    Task<List<StatusiStavka>> GetStatusiAsync(IzvjestajSearchObject search, CancellationToken ct = default);
    Task<List<OcjeneStavka>> GetOcjeneAsync(IzvjestajSearchObject search, CancellationToken ct = default);
}
