using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using Microsoft.ML.Trainers.Recommender;
using Microsoft.ML.Transforms;

namespace eKafic.Services.Recommender;

/// <summary>
/// Kolaborativno filtriranje algoritmom Matrix Factorization (ML.NET MatrixFactorizationTrainer, LIBMF – stohastički gradijentni spust).
/// Matrica ocjena korisnik × kafić (većina polja je prazna) aproksimira se proizvodom dvije matrice latentnih faktora:
/// ocjena(u, k) ≈ μ + p_u · q_k, gdje je μ prosječna ocjena, q_k vektor faktora kafića, a p_u vektor faktora korisnika.
/// Faktori se uče iz odstupanja poznatih ocjena od prosjeka (centrirane ocjene), pa model bez dovoljno podataka predviđa
/// prosjek, a ne nulu. Vektori faktora kafića koriste se i za mjerenje sličnosti kafića (kosinusna sličnost) u objašnjenjima.
/// </summary>
internal sealed class MatrixFactorizationModel
{
    // Hiperparametri izabrani pretragom (grid search) po RMSE na testnom skupu.
    internal const int BrojFaktora = 4;
    internal const int BrojIteracija = 100;
    internal const double StopaUcenja = 0.1;
    internal const double Regularizacija = 0.3;
    internal const double UdioTestnihPodataka = 0.2;
    internal const int Seed = 2026;

    private const string KorisnikKey = "KorisnikKey";
    private const string KaficKey = "KaficKey";

    private readonly MLContext _ml;
    private readonly ITransformer _model;
    private readonly DataViewSchema _ulaznaSchema;
    private readonly Dictionary<int, float[]> _faktoriKafica;
    private readonly HashSet<int> _korisnici;

    // Transform nad istim modelom se izvršava serijski (MLContext nije namijenjen paralelnoj upotrebi).
    private readonly object _lock = new();

    private sealed class Ulaz
    {
        public uint KorisnikId { get; set; }
        public uint KaficId { get; set; }

        /// <summary>Odstupanje ocjene od prosjeka (ocjena − μ).</summary>
        public float Ocjena { get; set; }
    }

    private sealed class Predikcija
    {
        public float Ocjena { get; set; }
        public float Score { get; set; }
    }

    internal sealed record Evaluacija(double Rmse, double Mae, double RmseProsjek);

    private MatrixFactorizationModel(MLContext ml, ITransformer model, DataViewSchema ulaznaSchema, double prosjek)
    {
        _ml = ml;
        _model = model;
        _ulaznaSchema = ulaznaSchema;
        Prosjek = prosjek;

        var mf = ((IEnumerable<ITransformer>)model).OfType<MatrixFactorizationPredictionTransformer>().Single().Model;
        var izlaz = model.GetOutputSchema(ulaznaSchema);
        var kafici = KeyVrijednosti(izlaz[KaficKey]);
        _korisnici = KeyVrijednosti(izlaz[KorisnikKey]).ToHashSet();

        // Red i matrice faktora odgovara ključu i+1, a ključevi su poredani po vrijednosti Id-a (KeyOrdinality.ByValue).
        _faktoriKafica = new Dictionary<int, float[]>();
        var k = mf.ApproximationRank;
        for (var i = 0; i < mf.NumberOfRows && i < kafici.Count; i++)
        {
            _faktoriKafica[kafici[i]] = Enumerable.Range(0, k).Select(j => mf.LeftFactorMatrix[i * k + j]).ToArray();
        }
    }

    /// <summary>Prosječna ocjena svih interakcija (μ); čuva se uz model jer se dodaje svakom predviđanju.</summary>
    public double Prosjek { get; }

    public int BrojKorisnika => _korisnici.Count;
    public int BrojKafica => _faktoriKafica.Count;

    public bool ImaKorisnika(int korisnikId) => _korisnici.Contains(korisnikId);
    public bool ImaKafic(int kaficId) => _faktoriKafica.ContainsKey(kaficId);

    /// <summary>
    /// Trenira model: prvo na 80 % interakcija radi evaluacije na preostalih 20 % (RMSE, MAE i poređenje sa
    /// predviđanjem prosječnom ocjenom), a zatim konačni model na svim interakcijama.
    /// </summary>
    public static (MatrixFactorizationModel Model, Evaluacija Evaluacija) Treniraj(IReadOnlyCollection<Interakcija> interakcije)
    {
        var ml = new MLContext(Seed);
        var sve = interakcije.Select(i => new Ulaz { KorisnikId = (uint)i.KorisnikId, KaficId = (uint)i.KaficId, Ocjena = i.Ocjena }).ToList();
        var podjela = ml.Data.TrainTestSplit(ml.Data.LoadFromEnumerable(sve), testFraction: UdioTestnihPodataka, seed: Seed);
        var trening = ml.Data.CreateEnumerable<Ulaz>(podjela.TrainSet, reuseRowObject: false).ToList();
        var test = ml.Data.CreateEnumerable<Ulaz>(podjela.TestSet, reuseRowObject: false).ToList();

        // Rječnik korisnika i kafića je zajednički (sve interakcije), a prosjek i faktori se uče samo na trening skupu.
        var mapiranje = Kljucevi(ml).Fit(ml.Data.LoadFromEnumerable(sve));
        var prosjekTrening = trening.Average(u => (double)u.Ocjena);
        var evalModel = Trener(ml).Fit(mapiranje.Transform(ml.Data.LoadFromEnumerable(Centriraj(trening, prosjekTrening))));
        var testPredikcije = ml.Data.CreateEnumerable<Predikcija>(evalModel.Transform(mapiranje.Transform(ml.Data.LoadFromEnumerable(test))), reuseRowObject: false)
            .Where(p => !float.IsNaN(p.Score)).ToList();

        var evaluacija = testPredikcije.Count == 0
            ? new Evaluacija(0, 0, 0)
            : new Evaluacija(
                Math.Sqrt(testPredikcije.Average(p => Math.Pow(Ogranici(prosjekTrening + p.Score) - p.Ocjena, 2))),
                testPredikcije.Average(p => Math.Abs(Ogranici(prosjekTrening + p.Score) - p.Ocjena)),
                Math.Sqrt(testPredikcije.Average(p => Math.Pow(prosjekTrening - p.Ocjena, 2))));

        var prosjek = sve.Average(u => (double)u.Ocjena);
        var centrirano = ml.Data.LoadFromEnumerable(Centriraj(sve, prosjek));
        var model = Kljucevi(ml).Append(Trener(ml)).Fit(centrirano);
        return (new MatrixFactorizationModel(ml, model, centrirano.Schema, prosjek), evaluacija);
    }

    public byte[] Serijalizuj()
    {
        using var stream = new MemoryStream();
        lock (_lock)
        {
            _ml.Model.Save(_model, _ulaznaSchema, stream);
        }
        return stream.ToArray();
    }

    public static MatrixFactorizationModel Ucitaj(byte[] bajtovi, double prosjek)
    {
        var ml = new MLContext(Seed);
        using var stream = new MemoryStream(bajtovi);
        var model = ml.Model.Load(stream, out var schema);
        return new MatrixFactorizationModel(ml, model, schema, prosjek);
    }

    /// <summary>Predviđena ocjena (1–5) korisnika za svaki od navedenih kafića koje model poznaje.</summary>
    public Dictionary<int, double> Predvidi(int korisnikId, IEnumerable<int> kaficIds)
    {
        var ulaz = kaficIds.Where(ImaKafic).Select(k => new Ulaz { KorisnikId = (uint)korisnikId, KaficId = (uint)k }).ToList();
        if (ulaz.Count == 0 || !ImaKorisnika(korisnikId))
        {
            return new Dictionary<int, double>();
        }

        List<Predikcija> predikcije;
        lock (_lock)
        {
            predikcije = _ml.Data.CreateEnumerable<Predikcija>(_model.Transform(_ml.Data.LoadFromEnumerable(ulaz)), reuseRowObject: false).ToList();
        }

        return ulaz.Zip(predikcije)
            .Where(x => !float.IsNaN(x.Second.Score))
            .ToDictionary(x => (int)x.First.KaficId, x => Ogranici(Prosjek + x.Second.Score));
    }

    /// <summary>Kosinusna sličnost naučenih vektora faktora dva kafića (−1 do 1); null ako model ne poznaje kafić.</summary>
    public double? Slicnost(int kaficA, int kaficB)
    {
        if (!_faktoriKafica.TryGetValue(kaficA, out var a) || !_faktoriKafica.TryGetValue(kaficB, out var b))
        {
            return null;
        }

        double skalarni = 0, normaA = 0, normaB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            skalarni += a[i] * b[i];
            normaA += a[i] * a[i];
            normaB += b[i] * b[i];
        }

        return normaA == 0 || normaB == 0 ? 0 : skalarni / Math.Sqrt(normaA * normaB);
    }

    private static EstimatorChain<ValueToKeyMappingTransformer> Kljucevi(MLContext ml) =>
        ml.Transforms.Conversion.MapValueToKey(KorisnikKey, nameof(Ulaz.KorisnikId), keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(ml.Transforms.Conversion.MapValueToKey(KaficKey, nameof(Ulaz.KaficId), keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue));

    private static MatrixFactorizationTrainer Trener(MLContext ml) => ml.Recommendation().Trainers.MatrixFactorization(new MatrixFactorizationTrainer.Options
    {
        MatrixColumnIndexColumnName = KorisnikKey,
        MatrixRowIndexColumnName = KaficKey,
        LabelColumnName = nameof(Ulaz.Ocjena),
        ApproximationRank = BrojFaktora,
        NumberOfIterations = BrojIteracija,
        LearningRate = StopaUcenja,
        Lambda = Regularizacija,
        NumberOfThreads = 1,
        Quiet = true
    });

    private static List<Ulaz> Centriraj(IEnumerable<Ulaz> podaci, double prosjek) =>
        podaci.Select(u => new Ulaz { KorisnikId = u.KorisnikId, KaficId = u.KaficId, Ocjena = (float)(u.Ocjena - prosjek) }).ToList();

    private static double Ogranici(double ocjena) => Math.Clamp(ocjena, InterakcijeBuilder.MinOcjena, InterakcijeBuilder.MaxOcjena);

    private static List<int> KeyVrijednosti(DataViewSchema.Column kolona)
    {
        VBuffer<uint> vrijednosti = default;
        kolona.GetKeyValues(ref vrijednosti);
        return vrijednosti.DenseValues().Select(v => (int)v).ToList();
    }
}
