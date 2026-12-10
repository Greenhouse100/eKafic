using eKafic.Model.Constants;
using eKafic.Model.Enums;
using eKafic.Model.Exceptions;
using eKafic.Model.Responses;
using eKafic.Services.Database;
using eKafic.Services.Helpers;
using eKafic.Services.Interfaces;
using eKafic.Services.Services;
using eKafic.Services.StateMachine;
using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Recommender;

/// <summary>
/// Preporuke kafića zasnovane na Matrix Factorization modelu (kolaborativno filtriranje): model predviđa ocjenu
/// koju bi korisnik dao kafiću, a objašnjenje se gradi iz naučene sličnosti sa kafićima koje je korisnik visoko ocijenio.
/// Detaljan opis: recommender-dokumentacija.md.
/// </summary>
public class RecommenderService : IRecommenderService
{
    /// <summary>Kafić se objašnjava sličnošću sa kafićem kojem je korisnik dao barem ovu ocjenu.</summary>
    internal const double MinOcjenaOmiljenog = 4.0;

    /// <summary>Najmanja kosinusna sličnost faktora da bi se objašnjenje pozvalo na sličan kafić.</summary>
    internal const double PragSlicnosti = 0.5;

    /// <summary>
    /// Kafić s kojim je korisnik već imao interakciju rangira se za 0,3 zvjezdice niže, kako bi preporuke otkrivale i nova
    /// mjesta. Umanjenje je fiksno (a ne procentualno), pa novi kafić prednost dobija samo kada je predviđen približno
    /// jednako dobro kao poznati, a ne kada je osrednji.
    /// </summary>
    internal const double UmanjenjePoznatogKafica = 0.3;

    // Hladni start i lista "Popularno" (nisu dio ML modela): bayesovski izglađena prosječna ocjena.
    internal const double BayesPrior = 3.5;
    internal const int BayesBrojGlasova = 3;
    internal const int DanaPopularnost = 7;

    private readonly EKaficContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly PreporukaModelCache _cache;

    public RecommenderService(EKaficContext db, ICurrentUserService currentUser, PreporukaModelCache cache)
    {
        _db = db;
        _currentUser = currentUser;
        _cache = cache;
    }

    private sealed record KaficPodaci(int Id, string Naziv, double ZbirOcjena, int BrojOcjena, int NedavneRezervacije)
    {
        public double BayesOcjena => (ZbirOcjena + BayesPrior * BayesBrojGlasova) / (BrojOcjena + BayesBrojGlasova);
    }

    public async Task<List<PreporukaResponse>> GetZaKorisnikaAsync(int broj, CancellationToken ct = default)
    {
        broj = OgraniciBroj(broj);
        var korisnikId = _currentUser.KorisnikId;
        var sada = Vrijeme.UtcSada;
        var kafici = await UcitajKaficeAsync(sada, ct);

        // Kafići u kojima korisnik već ima predstojeću rezervaciju se ne preporučuju.
        var aktivne = await _db.Rezervacije.AsNoTracking()
            .Where(r => r.KorisnikId == korisnikId && r.Kraj > sada && RezervacijaStateMachine.AktivniStatusi.Contains(r.Status))
            .Select(r => r.Sto.KaficId).Distinct().ToListAsync(ct);
        var kandidati = kafici.Where(k => !aktivne.Contains(k.Id)).ToList();

        var model = await _cache.GetAsync(_db, ct);
        if (model == null || !model.ImaKorisnika(korisnikId))
        {
            return await HladniStartAsync(kandidati, broj, sada, ct);
        }

        var mojeOcjene = (await InterakcijeBuilder.UcitajAsync(_db, korisnikId, ct)).ToDictionary(i => i.KaficId, i => (double)i.Ocjena);
        var predikcije = model.Predvidi(korisnikId, kandidati.Select(k => k.Id));
        var nazivi = kafici.ToDictionary(k => k.Id, k => k.Naziv);

        var najbolji = predikcije
            .Select(p => (KaficId: p.Key, Ocjena: p.Value, Rang: mojeOcjene.ContainsKey(p.Key) ? p.Value - UmanjenjePoznatogKafica : p.Value))
            .OrderByDescending(p => p.Rang).ThenByDescending(p => p.Ocjena)
            .Take(broj)
            .Select(p => (p.KaficId, Skor: Math.Round(p.Ocjena, 2), Objasnjenje: Objasni(model, p.KaficId, p.Ocjena, mojeOcjene, nazivi)))
            .ToList();

        return await MapirajAsync(najbolji, sada, ct);
    }

    public async Task<List<PreporukaResponse>> GetSlicniAsync(int kaficId, int broj, CancellationToken ct = default)
    {
        broj = OgraniciBroj(broj);
        var sada = Vrijeme.UtcSada;
        var kafici = await UcitajKaficeAsync(sada, ct);
        var izvor = kafici.FirstOrDefault(k => k.Id == kaficId) ?? throw new NotFoundException("Kafić nije pronađen.");

        var model = await _cache.GetAsync(_db, ct);
        if (model == null || !model.ImaKafic(kaficId))
        {
            return new List<PreporukaResponse>();
        }

        var slicni = kafici.Where(k => k.Id != kaficId)
            .Select(k => (k.Id, Slicnost: model.Slicnost(kaficId, k.Id)))
            .Where(x => x.Slicnost > 0)
            .OrderByDescending(x => x.Slicnost)
            .Take(broj)
            .Select(x => (x.Id, Skor: Math.Round(x.Slicnost!.Value, 2),
                Objasnjenje: $"Gosti kojima se sviđa „{izvor.Naziv}“ slično ocjenjuju i ovaj kafić (sličnost {x.Slicnost:0.00})."))
            .ToList();

        return await MapirajAsync(slicni, sada, ct);
    }

    public async Task<List<PreporukaResponse>> GetPopularnoAsync(int broj, CancellationToken ct = default)
    {
        broj = OgraniciBroj(broj);
        var sada = Vrijeme.UtcSada;
        var popularni = (await UcitajKaficeAsync(sada, ct))
            .OrderByDescending(k => k.NedavneRezervacije).ThenByDescending(k => k.BayesOcjena)
            .Take(broj)
            .Select(k => (k.Id, Skor: (double)k.NedavneRezervacije,
                Objasnjenje: k.NedavneRezervacije > 0
                    ? $"Popularno ove sedmice — {k.NedavneRezervacije} rezervacija."
                    : "Još nema rezervacija ove sedmice."))
            .ToList();
        return await MapirajAsync(popularni, sada, ct);
    }

    /// <summary>
    /// Objašnjenje preporuke: kafić koji je korisnik visoko ocijenio i čiji su naučeni faktori najsličniji
    /// preporučenom kafiću; ako takvog nema, navodi se predviđena ocjena i signali iz kojih je naučena.
    /// </summary>
    private static string Objasni(MatrixFactorizationModel model, int kaficId, double ocjena,
        Dictionary<int, double> mojeOcjene, Dictionary<int, string> nazivi)
    {
        var slican = mojeOcjene
            .Where(o => o.Key != kaficId && o.Value >= MinOcjenaOmiljenog && nazivi.ContainsKey(o.Key))
            .Select(o => (KaficId: o.Key, Slicnost: model.Slicnost(kaficId, o.Key) ?? 0))
            .OrderByDescending(x => x.Slicnost)
            .FirstOrDefault();

        if (slican.KaficId != 0 && slican.Slicnost >= PragSlicnosti)
        {
            return $"Gosti sa sličnim ukusom kao tvoj, kojima se sviđa „{nazivi[slican.KaficId]}“, visoko ocjenjuju i ovaj kafić. " +
                   $"Predviđena ocjena za tebe: {ocjena:0.0}★";
        }

        return mojeOcjene.ContainsKey(kaficId)
            ? $"Ovaj kafić već poznaješ (posjeta, ocjena, omiljeni ili pregled); model predviđa da bi mu dao ocjenu {ocjena:0.0}★."
            : $"Model predviđa da bi ovom kafiću dao ocjenu {ocjena:0.0}★, na osnovu tvojih rezervacija, ocjena, omiljenih i pregledanih kafića.";
    }

    /// <summary>
    /// Hladni start (nije ML): korisnik koji još nema interakcija u posljednjem modelu dobija najbolje ocijenjene kafiće
    /// (bayesovski prosjek), dok se nakon prve rezervacije ili ocjene ne uključi u sljedeće treniranje modela.
    /// </summary>
    private async Task<List<PreporukaResponse>> HladniStartAsync(List<KaficPodaci> kandidati, int broj, DateTime sada, CancellationToken ct)
    {
        var lista = kandidati.OrderByDescending(k => k.BayesOcjena).ThenByDescending(k => k.NedavneRezervacije)
            .Take(broj)
            .Select(k => (k.Id, Skor: Math.Round(k.BayesOcjena, 2),
                Objasnjenje: k.BrojOcjena > 0
                    ? $"Još nemamo dovoljno tvojih podataka za ličnu preporuku; ovaj kafić je među najbolje ocijenjenima ({k.ZbirOcjena / k.BrojOcjena:0.0}★, {k.BrojOcjena} recenzija)."
                    : "Još nemamo dovoljno tvojih podataka za ličnu preporuku; ovaj kafić još nema recenzija."))
            .ToList();
        return await MapirajAsync(lista, sada, ct);
    }

    private async Task<List<KaficPodaci>> UcitajKaficeAsync(DateTime sada, CancellationToken ct)
    {
        var granica = sada.AddDays(-DanaPopularnost);
        var lista = await _db.Kafici.AsNoTracking().Where(k => k.Aktivan).Select(k => new
        {
            k.Id,
            k.Naziv,
            ZbirOcjena = k.Recenzije.Sum(r => (double?)r.Ocjena) ?? 0,
            BrojOcjena = k.Recenzije.Count,
            NedavneRezervacije = k.Stolovi.SelectMany(s => s.Rezervacije).Count(r => r.DatumKreiranja >= granica
                && r.Status != StatusRezervacije.Odbijena && r.Status != StatusRezervacije.Otkazana)
        }).ToListAsync(ct);

        return lista.Select(k => new KaficPodaci(k.Id, k.Naziv, k.ZbirOcjena, k.BrojOcjena, k.NedavneRezervacije)).ToList();
    }

    private static int OgraniciBroj(int broj) => Math.Clamp(broj, 1, AppConstants.MaxBrojPreporuka);

    private async Task<List<PreporukaResponse>> MapirajAsync(List<(int KaficId, double Skor, string Objasnjenje)> stavke, DateTime sada, CancellationToken ct)
    {
        var ids = stavke.Select(s => s.KaficId).ToList();
        var kafici = await _db.Kafici.AsNoTracking().Where(k => ids.Contains(k.Id))
            .Select(KaficService.ListProjekcija(_db, _currentUser.KorisnikId, sada))
            .ToDictionaryAsync(k => k.Id, ct);

        return stavke.Where(s => kafici.ContainsKey(s.KaficId)).Select(s => new PreporukaResponse
        {
            Kafic = kafici[s.KaficId],
            Skor = s.Skor,
            Objasnjenje = s.Objasnjenje
        }).ToList();
    }
}
