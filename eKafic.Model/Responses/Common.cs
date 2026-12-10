namespace eKafic.Model.Responses;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

/// <summary>Standardizovan odgovor o grešci koji API vraća klijentu.</summary>
public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]> Errors { get; set; } = new();
}

/// <summary>Jednostavan prikaz referentnog zapisa (Id + naziv) za padajuće liste.</summary>
public class LookupResponse
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
}

/// <summary>Poruka o uspjehu za korisnika (npr. nakon zahtjeva za reset lozinke).</summary>
public class PorukaResponse
{
    public string Message { get; set; } = string.Empty;
}

/// <summary>Id novokreiranog zapisa.</summary>
public class IdResponse
{
    public int Id { get; set; }
}

public class OmiljeniResponse
{
    public bool JeOmiljeni { get; set; }
}

public class BrojResponse
{
    public int Broj { get; set; }
}
