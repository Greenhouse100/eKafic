namespace eKafic.Services.Interfaces;

/// <summary>Periodični poslovi nad rezervacijama (pokreće ih hosted servis u API-ju).</summary>
public interface IRezervacijaPozadinskiService
{
    Task<int> PosaljiPodsjetnikeAsync(CancellationToken ct = default);
    Task<int> OdbijIstekleZahtjeveAsync(CancellationToken ct = default);
}
