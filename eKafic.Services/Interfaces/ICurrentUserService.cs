namespace eKafic.Services.Interfaces;

/// <summary>Podaci o trenutno prijavljenom korisniku (čitaju se isključivo iz JWT tokena).</summary>
public interface ICurrentUserService
{
    int KorisnikId { get; }
    bool IsAdmin { get; }
    bool IsRadnik { get; }
    bool IsKorisnik { get; }

    /// <summary>Jedinstveni identifikator (jti) tokena kojim je poslan zahtjev.</summary>
    string TokenId { get; }

    /// <summary>Vrijeme isteka tokena kojim je poslan zahtjev (UTC).</summary>
    DateTime TokenIstice { get; }
}
