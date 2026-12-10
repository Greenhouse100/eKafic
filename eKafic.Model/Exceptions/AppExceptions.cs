namespace eKafic.Model.Exceptions;

/// <summary>
/// Kršenje poslovnog pravila ili neispravan zahtjev (HTTP 400). Ako je navedeno polje,
/// poruka se vraća i kao greška tog polja kako bi se prikazala ispod kontrole na formi.
/// </summary>
public class BusinessException : Exception
{
    public BusinessException(string message, string? polje = null) : base(message)
    {
        Polje = polje;
    }

    /// <summary>Naziv polja iz requesta na koje se greška odnosi (npr. nameof(RegisterRequest.Email)).</summary>
    public string? Polje { get; }
}

/// <summary>Traženi zapis ne postoji (HTTP 404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Korisnik nema pravo na traženu akciju nad zapisom (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

/// <summary>Konflikt sa postojećim stanjem, npr. zauzet termin ili duplikat (HTTP 409).</summary>
public class ConflictException : BusinessException
{
    public ConflictException(string message, string? polje = null) : base(message, polje) { }
}

/// <summary>Neispravni pristupni podaci ili nevažeći token (HTTP 401).</summary>
public class UnauthorizedAppException : Exception
{
    public UnauthorizedAppException(string message) : base(message) { }
}
