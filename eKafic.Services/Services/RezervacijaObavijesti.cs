using eKafic.Model.Messages;
using eKafic.Services.Database;
using eKafic.Services.Helpers;

namespace eKafic.Services.Services;

/// <summary>
/// Sastavlja in-app notifikacije i e-mail poruke za događaje nad rezervacijom.
/// Notifikacija se samo dodaje u kontekst; snimanje radi pozivajući servis u istoj operaciji.
/// </summary>
internal static class RezervacijaObavijesti
{
    public static string Termin(Rezervacija r) => Vrijeme.Termin(r.Pocetak, r.Kraj);

    /// <summary>Broj gostiju sa ispravnim padežom: 1 gost, 2–4 gosta, 5 i više gostiju.</summary>
    public static string BrojGostiju(int broj) => broj % 10 == 1 && broj % 100 != 11 ? $"{broj} gost"
        : broj % 10 is >= 2 and <= 4 && broj % 100 is < 12 or > 14 ? $"{broj} gosta"
        : $"{broj} gostiju";

    public static void DodajNotifikaciju(EKaficContext db, Rezervacija r, string naslov, string tekst)
    {
        db.Notifikacije.Add(new Notifikacija
        {
            KorisnikId = r.KorisnikId,
            RezervacijaId = r.Id == 0 ? null : r.Id,
            Rezervacija = r.Id == 0 ? r : null,
            Naslov = naslov,
            Tekst = tekst,
            Datum = Vrijeme.UtcSada,
            Procitana = false
        });
    }

    public static EmailMessage Email(Korisnik korisnik, string naslov, string tekst) => new()
    {
        To = korisnik.Email,
        ToName = $"{korisnik.Ime} {korisnik.Prezime}",
        Subject = $"eKafić – {naslov}",
        Body = $"Zdravo {korisnik.Ime},\n\n{tekst}\n\neKafić tim"
    };
}
