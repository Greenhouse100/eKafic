using eKafic.Model.Constants;
using eKafic.Model.Enums;

namespace eKafic.Model.SearchObjects;

public class BaseSearchObject
{
    private int _pageSize = AppConstants.DefaultPageSize;
    private int _page = 1;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    /// <summary>Broj zapisa po stranici; ograničen na AppConstants.MaxPageSize.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? AppConstants.DefaultPageSize : Math.Min(value, AppConstants.MaxPageSize);
    }

    /// <summary>Slobodan tekst za pretragu (naziv, ime i sl.).</summary>
    public string? Tekst { get; set; }

    /// <summary>
    /// true = najnoviji zapisi prvi (administratorske liste, kako bi novododani zapis bio na vrhu);
    /// false = abecedno (padajuće liste).
    /// </summary>
    public bool NajnovijiPrvo { get; set; }
}

public class GradSearchObject : BaseSearchObject
{
    public int? DrzavaId { get; set; }
}

public class KaficSearchObject : BaseSearchObject
{
    public int? GradId { get; set; }
    public int? PogodnostId { get; set; }
    public bool? Aktivan { get; set; }
}

public class StoSearchObject : BaseSearchObject
{
    public int? KaficId { get; set; }
    public int? ZonaId { get; set; }
}

/// <summary>Dostupnost stolova kafića za termin i broj osoba (prikaz rasporeda pri rezervaciji).</summary>
public class StoDostupnostSearchObject : BaseSearchObject
{
    public int KaficId { get; set; }
    public DateTime Pocetak { get; set; }
    public DateTime Kraj { get; set; }
    public int BrojOsoba { get; set; }
}

public class RezervacijaSearchObject : BaseSearchObject
{
    public int? KaficId { get; set; }
    public StatusRezervacije? Status { get; set; }
    public DateTime? DatumOd { get; set; }
    public DateTime? DatumDo { get; set; }
}

public class MojeRezervacijeSearchObject : BaseSearchObject
{
    /// <summary>true = predstojeće (aktivne), false = historija.</summary>
    public bool Predstojece { get; set; } = true;
}

public class KorisnikSearchObject : BaseSearchObject
{
    public bool? Aktivan { get; set; }
    public string? Uloga { get; set; }
}

public class RecenzijaSearchObject : BaseSearchObject
{
    public int? KaficId { get; set; }
}

public class IzvjestajSearchObject
{
    public DateTime DatumOd { get; set; }
    public DateTime DatumDo { get; set; }
    public int? GradId { get; set; }
}
