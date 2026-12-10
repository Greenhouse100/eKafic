using System.ComponentModel.DataAnnotations;

namespace eKafic.Model.Requests;

internal static class Msg
{
    public const string Obavezno = "Polje je obavezno.";
    public const string Email = "Unesite validnu e-mail adresu u formatu ime@domena.ba.";
    public const string Telefon = "Unesite broj telefona u formatu +387 6X XXX XXX (dozvoljene su cifre, razmaci, / i -; 6–20 znakova).";
    public const string TelefonRegex = @"^\+?[0-9][0-9 /\-]{5,19}$";
    public const string Lozinka = "Lozinka mora imati najmanje 6 znakova.";
    public const string LozinkePotvrda = "Lozinka i potvrda lozinke se ne podudaraju.";
}

// ---------------- Autentifikacija i profil ----------------

public class LoginRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    public string KorisnickoIme { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    public string Lozinka { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ime mora imati između 2 i 50 znakova.")]
    public string Ime { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Prezime mora imati između 2 i 50 znakova.")]
    public string Prezime { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [EmailAddress(ErrorMessage = Msg.Email)]
    [StringLength(100, ErrorMessage = "E-mail može imati najviše 100 znakova.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [RegularExpression(@"^[a-zA-Z0-9._]{3,30}$", ErrorMessage = "Korisničko ime mora imati 3–30 znakova: slova, cifre, tačka ili donja crta.")]
    public string KorisnickoIme { get; set; } = string.Empty;

    [RegularExpression(Msg.TelefonRegex, ErrorMessage = Msg.Telefon)]
    public string? Telefon { get; set; }

    public int? GradId { get; set; }

    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = Msg.Lozinka)]
    public string Lozinka { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [Compare(nameof(Lozinka), ErrorMessage = Msg.LozinkePotvrda)]
    public string LozinkaPotvrda { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [EmailAddress(ErrorMessage = Msg.Email)]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [EmailAddress(ErrorMessage = Msg.Email)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod mora imati tačno 6 cifara (npr. 123456).")]
    public string Kod { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = Msg.Lozinka)]
    public string NovaLozinka { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [Compare(nameof(NovaLozinka), ErrorMessage = Msg.LozinkePotvrda)]
    public string NovaLozinkaPotvrda { get; set; } = string.Empty;
}

public abstract class KorisnikBaseUpdateRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ime mora imati između 2 i 50 znakova.")]
    public string Ime { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Prezime mora imati između 2 i 50 znakova.")]
    public string Prezime { get; set; } = string.Empty;

    [Required(ErrorMessage = Msg.Obavezno)]
    [EmailAddress(ErrorMessage = Msg.Email)]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(Msg.TelefonRegex, ErrorMessage = Msg.Telefon)]
    public string? Telefon { get; set; }

    public int? GradId { get; set; }

    /// <summary>Opcionalno; ako je prazno, lozinka se ne mijenja.</summary>
    [StringLength(100, MinimumLength = 6, ErrorMessage = Msg.Lozinka)]
    public string? NovaLozinka { get; set; }

    [Compare(nameof(NovaLozinka), ErrorMessage = Msg.LozinkePotvrda)]
    public string? NovaLozinkaPotvrda { get; set; }
}

/// <summary>Korisnik mijenja vlastite podatke; za promjenu lozinke mora potvrditi staru.</summary>
public class ProfilUpdateRequest : KorisnikBaseUpdateRequest
{
    public string? StaraLozinka { get; set; }
}

/// <summary>Administrator uređuje korisnika (i dodjeljuje mu ulogu); stara lozinka nije potrebna.</summary>
public class KorisnikAdminUpdateRequest : KorisnikBaseUpdateRequest
{
    public bool Aktivan { get; set; }

    /// <summary>Uloga korisnika: Admin, Korisnik ili Radnik.</summary>
    [Required(ErrorMessage = "Odaberite ulogu iz liste.")]
    public string Uloga { get; set; } = string.Empty;

    /// <summary>Kafić u kojem radi (obavezno samo za ulogu Radnik).</summary>
    public int? KaficId { get; set; }
}

public class SlikaRequest
{
    [Required(ErrorMessage = "Odaberite sliku (JPG ili PNG, najviše 2 MB).")]
    public string SlikaBase64 { get; set; } = string.Empty;
}

// ---------------- Referentni podaci ----------------

public class ReferentniPodatakRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Naziv mora imati između 2 i 50 znakova.")]
    public string Naziv { get; set; } = string.Empty;
}

public class GradRequest : ReferentniPodatakRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Odaberite državu iz liste.")]
    public int DrzavaId { get; set; }
}

// ---------------- Kafići ----------------

public class RadnoVrijemeRequest
{
    /// <summary>1 = ponedjeljak ... 7 = nedjelja.</summary>
    [Range(1, 7, ErrorMessage = "Dan u sedmici mora biti od 1 (ponedjeljak) do 7 (nedjelja).")]
    public int DanUSedmici { get; set; }

    /// <summary>Minute od ponoći (0–1439), npr. 480 = 08:00.</summary>
    [Range(0, 1439, ErrorMessage = "Vrijeme otvaranja mora biti između 00:00 i 23:59.")]
    public int OtvaraMinuta { get; set; }

    /// <summary>Minute od ponoći (1–1440), npr. 1440 = 24:00.</summary>
    [Range(1, 1440, ErrorMessage = "Vrijeme zatvaranja mora biti između 00:01 i 24:00.")]
    public int ZatvaraMinuta { get; set; }

    public bool Zatvoreno { get; set; }
}

public class KaficUpsertRequest
{
    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Naziv mora imati između 2 i 100 znakova.")]
    public string Naziv { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Opis može imati najviše 1000 znakova.")]
    public string? Opis { get; set; }

    [Required(ErrorMessage = Msg.Obavezno)]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Adresa mora imati između 3 i 150 znakova (npr. Ferhadija 12).")]
    public string Adresa { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Odaberite grad iz liste.")]
    public int GradId { get; set; }

    [Range(-90, 90, ErrorMessage = "Odaberite lokaciju na karti (geografska širina od -90 do 90).")]
    public double Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Odaberite lokaciju na karti (geografska dužina od -180 do 180).")]
    public double Longitude { get; set; }

    [Required(ErrorMessage = Msg.Obavezno)]
    [RegularExpression(Msg.TelefonRegex, ErrorMessage = Msg.Telefon)]
    public string Telefon { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = Msg.Email)]
    public string? Email { get; set; }

    public bool Aktivan { get; set; } = true;

    public List<int> PogodnostIds { get; set; } = new();

    [Required(ErrorMessage = "Unesite radno vrijeme za svih 7 dana.")]
    [MinLength(7, ErrorMessage = "Unesite radno vrijeme za svih 7 dana.")]
    [MaxLength(7, ErrorMessage = "Unesite radno vrijeme za svih 7 dana.")]
    public List<RadnoVrijemeRequest> RadnoVrijeme { get; set; } = new();

    /// <summary>Nova naslovna slika (base64). Null znači da se slika ne mijenja.</summary>
    public string? SlikaBase64 { get; set; }
}

// ---------------- Stolovi ----------------

public class StoUpsertRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Odaberite kafić.")]
    public int KaficId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Odaberite zonu iz liste.")]
    public int ZonaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Odaberite oblik stola iz liste.")]
    public int OblikStolaId { get; set; }

    [Required(ErrorMessage = Msg.Obavezno)]
    [RegularExpression(@"^[A-Za-zČĆŽŠĐčćžšđ0-9\-]{1,10}$", ErrorMessage = "Oznaka može imati 1–10 znakova: slova, cifre ili crtica (npr. S3, T-2).")]
    public string Oznaka { get; set; } = string.Empty;

    [Range(1, 20, ErrorMessage = "Broj mjesta mora biti između 1 i 20.")]
    public int BrojMjesta { get; set; }

    /// <summary>Relativna pozicija na rasporedu (0–1).</summary>
    [Range(0, 1, ErrorMessage = "Pozicija mora biti unutar rasporeda (0–1).")]
    public double PozicijaX { get; set; }

    [Range(0, 1, ErrorMessage = "Pozicija mora biti unutar rasporeda (0–1).")]
    public double PozicijaY { get; set; }

    public bool Aktivan { get; set; } = true;
}

/// <summary>Radnik označava sto zauzetim (gosti bez rezervacije) ili slobodnim.</summary>
public class ZauzetostRequest
{
    public bool Zauzet { get; set; }
}

// ---------------- Rezervacije ----------------

public class RezervacijaInsertRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Odaberite slobodan sto na rasporedu.")]
    public int StoId { get; set; }

    [Required(ErrorMessage = "Odaberite datum i vrijeme dolaska.")]
    public DateTime Pocetak { get; set; }

    [Required(ErrorMessage = "Odaberite vrijeme odlaska.")]
    public DateTime Kraj { get; set; }

    /// <summary>Broj gostiju koji dolaze u sklopu rezervacije (ne smije biti veći od broja mjesta za stolom).</summary>
    [Range(1, 20, ErrorMessage = "Broj gostiju mora biti između 1 i 20.")]
    public int BrojOsoba { get; set; }

    [StringLength(300, ErrorMessage = "Napomena može imati najviše 300 znakova.")]
    public string? Napomena { get; set; }
}

public class OdbijanjeRequest
{
    [Required(ErrorMessage = "Razlog odbijanja je obavezan.")]
    [StringLength(300, MinimumLength = 10, ErrorMessage = "Razlog odbijanja mora imati između 10 i 300 znakova.")]
    public string Razlog { get; set; } = string.Empty;
}

public class OtkazivanjeRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Odaberite razlog otkazivanja iz liste.")]
    public int RazlogOtkazivanjaId { get; set; }

    [StringLength(300, ErrorMessage = "Napomena može imati najviše 300 znakova.")]
    public string? Napomena { get; set; }
}

// ---------------- Recenzije ----------------

public class RecenzijaInsertRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Rezervacija je obavezna.")]
    public int RezervacijaId { get; set; }

    [Range(1, 5, ErrorMessage = "Ukupna ocjena mora biti od 1 do 5 zvjezdica.")]
    public int Ocjena { get; set; }

    [Range(1, 5, ErrorMessage = "Ocjena usluge mora biti od 1 do 5 zvjezdica.")]
    public int OcjenaUsluga { get; set; }

    [Range(1, 5, ErrorMessage = "Ocjena atmosfere mora biti od 1 do 5 zvjezdica.")]
    public int OcjenaAtmosfera { get; set; }

    [StringLength(500, ErrorMessage = "Komentar može imati najviše 500 znakova.")]
    public string? Komentar { get; set; }
}
