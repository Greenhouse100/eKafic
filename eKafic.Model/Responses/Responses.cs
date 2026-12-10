using eKafic.Model.Enums;

namespace eKafic.Model.Responses;

// ---------------- Korisnici ----------------

public class KorisnikResponse
{
    public int Id { get; set; }
    public string Ime { get; set; } = string.Empty;
    public string Prezime { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string KorisnickoIme { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public int? GradId { get; set; }
    public string? GradNaziv { get; set; }
    public bool Aktivan { get; set; }
    public DateTime DatumRegistracije { get; set; }
    public List<string> Uloge { get; set; } = new();
    public bool ImaSliku { get; set; }
    public int BrojRezervacija { get; set; }

    /// <summary>Kafić u kojem korisnik radi (samo za ulogu Radnik).</summary>
    public int? KaficId { get; set; }
    public string? KaficNaziv { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime Istice { get; set; }
    public KorisnikResponse Korisnik { get; set; } = new();
}

// ---------------- Referentni podaci ----------------

public class ReferentniPodatakResponse
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;

    /// <summary>Broj zapisa koji koriste ovaj podatak; ako je veći od 0 brisanje nije dozvoljeno.</summary>
    public int BrojKoristenja { get; set; }
}

public class GradResponse : ReferentniPodatakResponse
{
    public int DrzavaId { get; set; }
    public string DrzavaNaziv { get; set; } = string.Empty;
}

// ---------------- Kafići ----------------

public class RadnoVrijemeResponse
{
    public int DanUSedmici { get; set; }
    public int OtvaraMinuta { get; set; }
    public int ZatvaraMinuta { get; set; }
    public bool Zatvoreno { get; set; }
}

public class KaficListResponse
{
    public int Id { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public string Adresa { get; set; } = string.Empty;
    public int GradId { get; set; }
    public string GradNaziv { get; set; } = string.Empty;
    public double ProsjecnaOcjena { get; set; }
    public int BrojRecenzija { get; set; }
    public int BrojStolova { get; set; }
    public int SlobodnihStolovaSada { get; set; }
    public bool Aktivan { get; set; }
    public bool ImaSliku { get; set; }
    public bool JeOmiljeni { get; set; }
    public int BrojRezervacija { get; set; }

    /// <summary>Broj radnika dodijeljenih kafiću; kafić s radnicima ili rezervacijama se ne može obrisati.</summary>
    public int BrojRadnika { get; set; }
}

public class KaficDetailResponse : KaficListResponse
{
    public string? Opis { get; set; }
    public string Telefon { get; set; } = string.Empty;
    public string? Email { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public List<RadnoVrijemeResponse> RadnoVrijeme { get; set; } = new();
    public List<LookupResponse> Pogodnosti { get; set; } = new();
    public List<LookupResponse> Zone { get; set; } = new();
    public List<int> GalerijaIds { get; set; } = new();
}

// ---------------- Stolovi ----------------

public class StoResponse
{
    public int Id { get; set; }
    public int KaficId { get; set; }
    public int ZonaId { get; set; }
    public string ZonaNaziv { get; set; } = string.Empty;
    public int OblikStolaId { get; set; }
    public string OblikNaziv { get; set; } = string.Empty;
    public string Oznaka { get; set; } = string.Empty;
    public int BrojMjesta { get; set; }
    public double PozicijaX { get; set; }
    public double PozicijaY { get; set; }
    public bool Aktivan { get; set; }
    public int BrojBuducihRezervacija { get; set; }

    /// <summary>Ukupan broj rezervacija stola (uključujući historiju); sto sa rezervacijama se ne može obrisati.</summary>
    public int BrojRezervacija { get; set; }

    /// <summary>Sto je trenutno zauzet (označio radnik kafića).</summary>
    public bool TrenutnoZauzet { get; set; }
    public DateTime? ZauzetOd { get; set; }
}

public class StoDostupnostResponse : StoResponse
{
    public StatusStola Status { get; set; }
}

public class GuzvaSatResponse
{
    /// <summary>Sat u danu (0–23), npr. 18 = od 18:00 do 19:00.</summary>
    public int Sat { get; set; }

    /// <summary>Prosječna popunjenost stolova u tom satu (0–100 %).</summary>
    public int Procenat { get; set; }
}

public class GuzvaDanResponse
{
    /// <summary>1 = ponedjeljak ... 7 = nedjelja.</summary>
    public int DanUSedmici { get; set; }
    public bool Zatvoreno { get; set; }
    public List<GuzvaSatResponse> Sati { get; set; } = new();
}

/// <summary>Kada je u kafiću obično najviše, a kada najmanje ljudi.</summary>
public class KaficGuzvaResponse
{
    public int BrojSedmica { get; set; }
    public bool ImaPodataka { get; set; }
    public string NajviseGuzve { get; set; } = string.Empty;
    public string NajmanjeGuzve { get; set; } = string.Empty;
    public List<GuzvaDanResponse> Dani { get; set; } = new();
}

// ---------------- Rezervacije ----------------

public class RezervacijaResponse
{
    public int Id { get; set; }
    public string Sifra { get; set; } = string.Empty;
    public int KorisnikId { get; set; }
    public string KorisnikImePrezime { get; set; } = string.Empty;
    public string KorisnikEmail { get; set; } = string.Empty;
    public int KaficId { get; set; }
    public string KaficNaziv { get; set; } = string.Empty;
    public bool KaficImaSliku { get; set; }
    public int StoId { get; set; }
    public string StoOznaka { get; set; } = string.Empty;
    public string ZonaNaziv { get; set; } = string.Empty;
    public int BrojMjestaStola { get; set; }
    public DateTime Pocetak { get; set; }
    public DateTime Kraj { get; set; }
    public int BrojOsoba { get; set; }
    public string? Napomena { get; set; }
    public StatusRezervacije Status { get; set; }
    public DateTime DatumKreiranja { get; set; }
    public string? RazlogOdbijanja { get; set; }
    public string? RazlogOtkazivanja { get; set; }
    public bool ImaRecenziju { get; set; }
}

/// <summary>Stranica rezervacija za administratora, uz ukupan broj gostiju svih rezervacija koje odgovaraju filteru.</summary>
public class RezervacijeStranicaResponse : PagedResult<RezervacijaResponse>
{
    public int UkupnoGostiju { get; set; }
}

public class AkcijaInfo
{
    public AkcijaRezervacije Akcija { get; set; }
    public bool Dozvoljena { get; set; }

    /// <summary>Objašnjenje zašto akcija nije dozvoljena (prikazuje se uz onemogućeno dugme).</summary>
    public string? Razlog { get; set; }
}

public class RezervacijaHistorijaResponse
{
    public StatusRezervacije? StariStatus { get; set; }
    public StatusRezervacije NoviStatus { get; set; }
    public DateTime Datum { get; set; }
    public string IzvrsioImePrezime { get; set; } = string.Empty;
    public string IzvrsioUloga { get; set; } = string.Empty;
    public string? Napomena { get; set; }
}

public class RezervacijaDetailResponse : RezervacijaResponse
{
    public List<RezervacijaHistorijaResponse> Historija { get; set; } = new();
    public List<AkcijaInfo> Akcije { get; set; } = new();
}

// ---------------- Recenzije, notifikacije, preporuke ----------------

public class RecenzijaResponse
{
    public int Id { get; set; }
    public int KaficId { get; set; }
    public string KaficNaziv { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public int Ocjena { get; set; }
    public int OcjenaUsluga { get; set; }
    public int OcjenaAtmosfera { get; set; }
    public string? Komentar { get; set; }
    public DateTime Datum { get; set; }
}

public class NotifikacijaResponse
{
    public int Id { get; set; }
    public string Naslov { get; set; } = string.Empty;
    public string Tekst { get; set; } = string.Empty;
    public DateTime Datum { get; set; }
    public bool Procitana { get; set; }
    public int? RezervacijaId { get; set; }
}

public class PreporukaResponse
{
    public KaficListResponse Kafic { get; set; } = new();

    /// <summary>Predviđena ocjena (1–5) za personalizovane preporuke, odnosno sličnost (0–1) za slične kafiće.</summary>
    public double Skor { get; set; }
    public string Objasnjenje { get; set; } = string.Empty;
}

/// <summary>Jedno treniranje modela preporuke (historija i metrike evaluacije).</summary>
public class PreporukaModelResponse
{
    public int Id { get; set; }
    public DateTime DatumTreniranja { get; set; }
    public int BrojKorisnika { get; set; }
    public int BrojKafica { get; set; }
    public int BrojInterakcija { get; set; }
    public int BrojFaktora { get; set; }
    public int BrojIteracija { get; set; }
    public double Rmse { get; set; }
    public double Mae { get; set; }
    public double RmseProsjek { get; set; }
    public int TrajanjeMs { get; set; }
    public bool Aktivan { get; set; }
    public string Pokrenuo { get; set; } = string.Empty;
}

// ---------------- Izvještaji ----------------

public class ZauzetostStavka
{
    public int KaficId { get; set; }
    public string KaficNaziv { get; set; } = string.Empty;
    public string GradNaziv { get; set; } = string.Empty;
    public int BrojRezervacija { get; set; }

    /// <summary>Ukupan broj gostiju u potvrđenim i završenim rezervacijama perioda.</summary>
    public int BrojGostiju { get; set; }
    public double ProsjecanBrojOsoba { get; set; }
    public double RezervisanihSati { get; set; }

    /// <summary>Sati zauzetosti stolova koje su radnici evidentirali za goste bez rezervacije.</summary>
    public double SatiBezRezervacije { get; set; }
    public double KapacitetSati { get; set; }

    /// <summary>Popunjenost stolova u radnom vremenu: (rezervisani sati + sati bez rezervacije) / kapacitet.</summary>
    public double ZauzetostProcenat { get; set; }
}

public class StatusiStavka
{
    public int KaficId { get; set; }
    public string KaficNaziv { get; set; } = string.Empty;
    public int NaCekanju { get; set; }
    public int Potvrdjene { get; set; }
    public int Odbijene { get; set; }
    public int Otkazane { get; set; }
    public int Zavrsene { get; set; }
    public int Ukupno { get; set; }
}

public class OcjeneStavka
{
    public int KaficId { get; set; }
    public string KaficNaziv { get; set; } = string.Empty;
    public string GradNaziv { get; set; } = string.Empty;
    public double ProsjecnaOcjena { get; set; }
    public double ProsjecnaUsluga { get; set; }
    public double ProsjecnaAtmosfera { get; set; }
    public int BrojRecenzija { get; set; }
}
