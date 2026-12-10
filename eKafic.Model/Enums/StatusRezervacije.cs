namespace eKafic.Model.Enums;

/// <summary>
/// Statusi rezervacije. Dozvoljeni prelazi su definisani u RezervacijaStateMachine (eKafic.Services).
/// </summary>
public enum StatusRezervacije
{
    NaCekanju = 1,
    Potvrdjena = 2,
    Odbijena = 3,
    Otkazana = 4,
    Zavrsena = 5
}

public enum AkcijaRezervacije
{
    Potvrdi = 1,
    Odbij = 2,
    Otkazi = 3,
    Zavrsi = 4
}

public enum StatusStola
{
    Slobodan = 1,
    Zauzet = 2,
    PremaloMjesta = 3,
    Neaktivan = 4
}
