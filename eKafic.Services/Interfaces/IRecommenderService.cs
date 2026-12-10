using eKafic.Model.Responses;

namespace eKafic.Services.Interfaces;

/// <summary>Sistem preporuke; traženi broj preporuka se ograničava na 1 do AppConstants.MaxBrojPreporuka.</summary>
public interface IRecommenderService
{
    /// <summary>Personalizovane preporuke iz Matrix Factorization modela (predviđena ocjena + objašnjenje).</summary>
    Task<List<PreporukaResponse>> GetZaKorisnikaAsync(int broj, CancellationToken ct = default);

    /// <summary>Kafići najsličniji odabranom kafiću prema naučenim faktorima modela.</summary>
    Task<List<PreporukaResponse>> GetSlicniAsync(int kaficId, int broj, CancellationToken ct = default);

    /// <summary>Obična lista najpopularnijih kafića ove sedmice (nije dio ML modela).</summary>
    Task<List<PreporukaResponse>> GetPopularnoAsync(int broj, CancellationToken ct = default);
}
