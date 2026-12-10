using eKafic.Model.Responses;

namespace eKafic.Services.Interfaces;

/// <summary>Analiza gužve kafića po danima u sedmici i satima (rezervacije + zauzetost stolova koju unose radnici).</summary>
public interface IKaficAnalizaService
{
    Task<KaficGuzvaResponse> GetGuzvaAsync(int kaficId, CancellationToken ct = default);
}
