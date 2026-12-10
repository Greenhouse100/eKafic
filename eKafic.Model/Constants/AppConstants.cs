namespace eKafic.Model.Constants;

/// <summary>Poslovna ograničenja i limiti (jedno mjesto umjesto "magic numbers" po kodu).</summary>
public static class AppConstants
{
    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 20;
    public const int MaxSlikaBytes = 2 * 1024 * 1024;
    public const int MinSatiPrijeOtkazivanja = 2;
    public const int MinTrajanjeRezervacijeMinuta = 30;
    public const int MaxTrajanjeRezervacijeMinuta = 6 * 60;
    public const int MaxDanaUnaprijed = 60;
    public const int PodsjetnikMinutaPrije = 120;
    public const int ResetKodTrajanjeMinuta = 15;

    /// <summary>Nakon ovoliko pogrešnih unosa kod za reset lozinke se poništava (zaštita od pogađanja).</summary>
    public const int ResetKodMaxPokusaja = 5;

    public const int DefaultBrojPreporuka = 10;
    public const int MaxBrojPreporuka = 20;
    public const int DefaultBrojSlicnihKafica = 5;

    /// <summary>Model preporuke se automatski ponovo trenira kada je stariji od ovoliko sati.</summary>
    public const int PreporukeTreningIntervalSati = 6;

    /// <summary>Najmanji broj interakcija (korisnik–kafić) potreban za treniranje modela preporuke.</summary>
    public const int MinInterakcijaZaTrening = 10;

    /// <summary>Sto koji je radnik označio zauzetim ne može se rezervisati za termine koji počinju u narednih toliko minuta.</summary>
    public const int ZauzetSadaBlokiraMinuta = 120;

    /// <summary>Najduže trajanje jednog zauzeća stola bez rezervacije koje se uzima u analizu gužve.</summary>
    public const int MaxZauzeceBezRezervacijeMinuta = 6 * 60;

    /// <summary>Broj proteklih sedmica na osnovu kojih se računa analiza gužve kafića.</summary>
    public const int AnalizaGuzveSedmica = 8;
}
