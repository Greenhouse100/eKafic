using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Services.Database;

namespace eKafic.Services.StateMachine;

/// <summary>
/// Centralizovana logika statusa rezervacije: dozvoljeni prelazi i poslovna pravila za svaku akciju.
/// Kontroleri i drugi servisi ne mijenjaju status direktno, nego isključivo preko ove klase.
///
///   NaCekanju  --Potvrdi--> Potvrdjena --Zavrsi--> Zavrsena
///   NaCekanju  --Odbij----> Odbijena
///   NaCekanju / Potvrdjena --Otkazi--> Otkazana
/// </summary>
public static class RezervacijaStateMachine
{
    private static readonly Dictionary<(StatusRezervacije, AkcijaRezervacije), StatusRezervacije> Prelazi = new()
    {
        [(StatusRezervacije.NaCekanju, AkcijaRezervacije.Potvrdi)] = StatusRezervacije.Potvrdjena,
        [(StatusRezervacije.NaCekanju, AkcijaRezervacije.Odbij)] = StatusRezervacije.Odbijena,
        [(StatusRezervacije.NaCekanju, AkcijaRezervacije.Otkazi)] = StatusRezervacije.Otkazana,
        [(StatusRezervacije.Potvrdjena, AkcijaRezervacije.Otkazi)] = StatusRezervacije.Otkazana,
        [(StatusRezervacije.Potvrdjena, AkcijaRezervacije.Zavrsi)] = StatusRezervacije.Zavrsena,
    };

    /// <summary>Statusi u kojima rezervacija zauzima sto (koriste se u svim provjerama zauzetosti).</summary>
    public static readonly StatusRezervacije[] AktivniStatusi = { StatusRezervacije.NaCekanju, StatusRezervacije.Potvrdjena };

    public static string Naziv(StatusRezervacije status) => status switch
    {
        StatusRezervacije.NaCekanju => "Na čekanju",
        StatusRezervacije.Potvrdjena => "Potvrđena",
        StatusRezervacije.Odbijena => "Odbijena",
        StatusRezervacije.Otkazana => "Otkazana",
        StatusRezervacije.Zavrsena => "Završena",
        _ => status.ToString()
    };

    /// <summary>Procjenjuje da li je akcija dozvoljena i, ako nije, vraća razlog za prikaz korisniku.</summary>
    public static AkcijaInfo Procijeni(Rezervacija r, AkcijaRezervacije akcija, DateTime sada, bool isAdmin, bool isVlasnik)
    {
        string? razlog = null;

        if (!Prelazi.ContainsKey((r.Status, akcija)))
        {
            razlog = $"Akcija nije moguća jer je rezervacija u statusu „{Naziv(r.Status)}“.";
        }
        else
        {
            switch (akcija)
            {
                case AkcijaRezervacije.Potvrdi:
                    if (!isAdmin) razlog = "Samo administrator može potvrditi rezervaciju.";
                    else if (r.Pocetak <= sada) razlog = "Termin je već počeo; zahtjev se više ne može potvrditi.";
                    break;

                case AkcijaRezervacije.Odbij:
                    if (!isAdmin) razlog = "Samo administrator može odbiti rezervaciju.";
                    break;

                case AkcijaRezervacije.Otkazi:
                    if (!isAdmin && !isVlasnik)
                    {
                        razlog = "Rezervaciju može otkazati samo korisnik koji ju je napravio ili administrator.";
                    }
                    else if (r.Pocetak <= sada)
                    {
                        razlog = "Termin je već počeo; rezervacija se više ne može otkazati.";
                    }
                    else if (!isAdmin && r.Pocetak.AddHours(-AppConstants.MinSatiPrijeOtkazivanja) < sada)
                    {
                        razlog = $"Otkazivanje je moguće najkasnije {AppConstants.MinSatiPrijeOtkazivanja} sata prije termina.";
                    }
                    break;

                case AkcijaRezervacije.Zavrsi:
                    if (!isAdmin) razlog = "Samo administrator može označiti rezervaciju završenom.";
                    else if (r.Kraj > sada) razlog = "Rezervacija se može označiti završenom tek nakon isteka termina.";
                    break;
            }
        }

        return new AkcijaInfo { Akcija = akcija, Dozvoljena = razlog == null, Razlog = razlog };
    }

    public static List<AkcijaInfo> SveAkcije(Rezervacija r, DateTime sada, bool isAdmin, bool isVlasnik) =>
        Enum.GetValues<AkcijaRezervacije>().Select(a => Procijeni(r, a, sada, isAdmin, isVlasnik)).ToList();

    /// <summary>
    /// Primjenjuje akciju: provjerava pravila, mijenja status i dodaje zapis u audit historiju.
    /// </summary>
    public static void Primijeni(Rezervacija r, AkcijaRezervacije akcija, DateTime sada, bool isAdmin, bool isVlasnik,
        int? izvrsioKorisnikId, string? napomena)
    {
        var info = Procijeni(r, akcija, sada, isAdmin, isVlasnik);
        if (!info.Dozvoljena)
        {
            throw new BusinessException(info.Razlog!);
        }

        PromijeniStatus(r, Prelazi[(r.Status, akcija)], sada, izvrsioKorisnikId, napomena);
    }

    /// <summary>
    /// Sistemsko odbijanje zahtjeva koji nije obrađen do početka termina (bez provjere uloge).
    /// </summary>
    public static void OdbijSistemski(Rezervacija r, DateTime sada, string razlog)
    {
        if (r.Status != StatusRezervacije.NaCekanju)
        {
            throw new BusinessException($"Sistem može odbiti samo zahtjev na čekanju, a rezervacija je „{Naziv(r.Status)}“.");
        }

        r.RazlogOdbijanja = razlog;
        PromijeniStatus(r, StatusRezervacije.Odbijena, sada, null, razlog);
    }

    /// <summary>Kreira početni zapis u historiji za novu rezervaciju.</summary>
    public static void Inicijaliziraj(Rezervacija r, DateTime sada, int korisnikId)
    {
        r.Status = StatusRezervacije.NaCekanju;
        r.Historija.Add(new RezervacijaHistorija
        {
            StariStatus = null,
            NoviStatus = StatusRezervacije.NaCekanju,
            IzvrsioKorisnikId = korisnikId,
            Datum = sada,
            Napomena = "Zahtjev za rezervaciju poslan putem mobilne aplikacije."
        });
    }

    private static void PromijeniStatus(Rezervacija r, StatusRezervacije novi, DateTime sada, int? izvrsioKorisnikId, string? napomena)
    {
        r.Historija.Add(new RezervacijaHistorija
        {
            RezervacijaId = r.Id,
            StariStatus = r.Status,
            NoviStatus = novi,
            IzvrsioKorisnikId = izvrsioKorisnikId,
            Datum = sada,
            Napomena = napomena
        });
        r.Status = novi;
    }
}
