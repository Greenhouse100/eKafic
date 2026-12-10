using System.Linq.Expressions;
using eKafic.Model.Responses;
using eKafic.Services.Database;

namespace eKafic.Services.Services;

internal static class KorisnikMapper
{
    /// <summary>Projekcija u DTO (izvršava se u bazi, bez učitavanja slike).</summary>
    public static readonly Expression<Func<Korisnik, KorisnikResponse>> Projekcija = k => new KorisnikResponse
    {
        Id = k.Id,
        Ime = k.Ime,
        Prezime = k.Prezime,
        Email = k.Email,
        KorisnickoIme = k.KorisnickoIme,
        Telefon = k.Telefon,
        GradId = k.GradId,
        GradNaziv = k.Grad != null ? k.Grad.Naziv : null,
        Aktivan = k.Aktivan,
        DatumRegistracije = k.DatumRegistracije,
        Uloge = k.Uloge.Select(u => u.Uloga.Naziv).ToList(),
        ImaSliku = k.Slika != null,
        BrojRezervacija = k.Rezervacije.Count,
        KaficId = k.KaficId,
        KaficNaziv = k.Kafic != null ? k.Kafic.Naziv : null
    };
}
