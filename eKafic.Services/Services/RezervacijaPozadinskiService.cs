using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Model.Messages;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using eKafic.Services.StateMachine;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eKafic.Services.Services;

/// <summary>
/// Periodični poslovi nad rezervacijama: podsjetnici prije termina i sistemsko odbijanje
/// zahtjeva koji nisu obrađeni do početka termina (pokreće ih RezervacijeHostedService).
/// </summary>
public class RezervacijaPozadinskiService : IRezervacijaPozadinskiService
{
    private readonly EKaficContext _db;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<RezervacijaPozadinskiService> _logger;

    public RezervacijaPozadinskiService(EKaficContext db, IMessagePublisher publisher, ILogger<RezervacijaPozadinskiService> logger)
    {
        _db = db;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<int> PosaljiPodsjetnikeAsync(CancellationToken ct = default)
    {
        var sada = Vrijeme.UtcSada;
        var granica = sada.AddMinutes(AppConstants.PodsjetnikMinutaPrije);
        var rezervacije = await _db.Rezervacije.Include(r => r.Korisnik).Include(r => r.Sto).ThenInclude(s => s.Kafic)
            .Where(r => r.Status == StatusRezervacije.Potvrdjena && !r.PodsjetnikPoslan && r.Pocetak > sada && r.Pocetak <= granica)
            .ToListAsync(ct);

        var emailovi = new List<EmailMessage>();
        foreach (var r in rezervacije)
        {
            const string naslov = "Podsjetnik";
            var pocetak = Vrijeme.ULokalno(r.Pocetak);
            var tekst = $"Vaša rezervacija u „{r.Sto.Kafic.Naziv}“ počinje {pocetak:dd.MM.yyyy.} u {pocetak:HH:mm} (sto {r.Sto.Oznaka}, {RezervacijaObavijesti.BrojGostiju(r.BrojOsoba)}).";
            RezervacijaObavijesti.DodajNotifikaciju(_db, r, naslov, tekst);
            emailovi.Add(RezervacijaObavijesti.Email(r.Korisnik, naslov, tekst));
            r.PodsjetnikPoslan = true;
        }

        await _db.SaveChangesAsync(ct);
        foreach (var email in emailovi)
        {
            await _publisher.PublishEmailSafeAsync(_logger, email, ct);
        }

        return rezervacije.Count;
    }

    public async Task<int> OdbijIstekleZahtjeveAsync(CancellationToken ct = default)
    {
        var sada = Vrijeme.UtcSada;
        var istekle = await _db.Rezervacije.Include(r => r.Korisnik).Include(r => r.Sto).ThenInclude(s => s.Kafic)
            .Where(r => r.Status == StatusRezervacije.NaCekanju && r.Pocetak <= sada)
            .ToListAsync(ct);

        var emailovi = new List<EmailMessage>();
        foreach (var r in istekle)
        {
            RezervacijaStateMachine.OdbijSistemski(r, sada, "Kafić nije potvrdio zahtjev do početka termina.");
            const string naslov = "Rezervacija odbijena";
            var tekst = $"Zahtjev za rezervaciju u „{r.Sto.Kafic.Naziv}“ ({RezervacijaObavijesti.Termin(r)}) nije potvrđen do početka termina i automatski je odbijen.";
            RezervacijaObavijesti.DodajNotifikaciju(_db, r, naslov, tekst);
            emailovi.Add(RezervacijaObavijesti.Email(r.Korisnik, naslov, tekst));
        }

        await _db.SaveChangesAsync(ct);
        foreach (var email in emailovi)
        {
            await _publisher.PublishEmailSafeAsync(_logger, email, ct);
        }

        return istekle.Count;
    }
}
