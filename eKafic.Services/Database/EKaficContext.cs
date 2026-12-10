using Microsoft.EntityFrameworkCore;

namespace eKafic.Services.Database;

public class EKaficContext : DbContext
{
    public EKaficContext(DbContextOptions<EKaficContext> options) : base(options) { }

    public DbSet<Drzava> Drzave => Set<Drzava>();
    public DbSet<Grad> Gradovi => Set<Grad>();
    public DbSet<Zona> Zone => Set<Zona>();
    public DbSet<OblikStola> ObliciStola => Set<OblikStola>();
    public DbSet<Pogodnost> Pogodnosti => Set<Pogodnost>();
    public DbSet<RazlogOtkazivanja> RazloziOtkazivanja => Set<RazlogOtkazivanja>();
    public DbSet<Uloga> Uloge => Set<Uloga>();
    public DbSet<KorisnikUloga> KorisniciUloge => Set<KorisnikUloga>();
    public DbSet<KaficPogodnost> KaficiPogodnosti => Set<KaficPogodnost>();

    public DbSet<Korisnik> Korisnici => Set<Korisnik>();
    public DbSet<Kafic> Kafici => Set<Kafic>();
    public DbSet<KaficSlika> KaficiSlike => Set<KaficSlika>();
    public DbSet<RadnoVrijeme> RadnaVremena => Set<RadnoVrijeme>();
    public DbSet<Sto> Stolovi => Set<Sto>();
    public DbSet<Rezervacija> Rezervacije => Set<Rezervacija>();
    public DbSet<RezervacijaHistorija> RezervacijeHistorija => Set<RezervacijaHistorija>();
    public DbSet<Recenzija> Recenzije => Set<Recenzija>();
    public DbSet<OmiljeniKafic> OmiljeniKafici => Set<OmiljeniKafic>();
    public DbSet<PregledKafica> PreglediKafica => Set<PregledKafica>();
    public DbSet<Notifikacija> Notifikacije => Set<Notifikacija>();
    public DbSet<OpozvaniToken> OpozvaniTokeni => Set<OpozvaniToken>();
    public DbSet<ZauzetostStola> ZauzetostiStolova => Set<ZauzetostStola>();
    public DbSet<PreporukaModel> PreporukeModeli => Set<PreporukaModel>();

    /// <summary>
    /// Sva vremena se u bazi čuvaju u UTC-u. Vrijednosti označene kao lokalno vrijeme
    /// (npr. termini testnih podataka) pretvaraju se u UTC prije snimanja.
    /// </summary>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PretvoriLokalnaVremenaUUtc();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void PretvoriLokalnaVremenaUUtc()
    {
        foreach (var entry in ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            foreach (var property in entry.Properties)
            {
                if (property.CurrentValue is DateTime { Kind: DateTimeKind.Local } vrijeme)
                {
                    property.CurrentValue = vrijeme.ToUniversalTime();
                }
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Brisanje roditelja je zabranjeno (Restrict) dok ga koriste drugi zapisi;
        // kaskadno brisanje je dozvoljeno samo za zavisne podatke kafića i uloge korisnika.

        // ---------- Referentne tabele ----------
        b.Entity<Drzava>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<Grad>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => new { x.DrzavaId, x.Naziv }).IsUnique();
            e.HasOne(x => x.Drzava).WithMany(x => x.Gradovi).HasForeignKey(x => x.DrzavaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Zona>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<OblikStola>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<Pogodnost>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<RazlogOtkazivanja>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<Uloga>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(30);
            e.HasIndex(x => x.Naziv).IsUnique();
        });

        b.Entity<KorisnikUloga>(e =>
        {
            e.HasKey(x => new { x.KorisnikId, x.UlogaId });
            e.HasOne(x => x.Korisnik).WithMany(x => x.Uloge).HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Uloga).WithMany().HasForeignKey(x => x.UlogaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<KaficPogodnost>(e =>
        {
            e.HasKey(x => new { x.KaficId, x.PogodnostId });
            e.HasOne(x => x.Kafic).WithMany(x => x.Pogodnosti).HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Pogodnost).WithMany().HasForeignKey(x => x.PogodnostId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Glavne tabele ----------
        b.Entity<Korisnik>(e =>
        {
            e.Property(x => x.Ime).IsRequired().HasMaxLength(50);
            e.Property(x => x.Prezime).IsRequired().HasMaxLength(50);
            e.Property(x => x.Email).IsRequired().HasMaxLength(100);
            e.Property(x => x.KorisnickoIme).IsRequired().HasMaxLength(30);
            e.Property(x => x.Telefon).HasMaxLength(20);
            e.Property(x => x.LozinkaHash).IsRequired().HasMaxLength(200);
            e.Property(x => x.LozinkaSalt).IsRequired().HasMaxLength(200);
            e.Property(x => x.ResetKodHash).HasMaxLength(200);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.KorisnickoIme).IsUnique();
            e.HasOne(x => x.Grad).WithMany().HasForeignKey(x => x.GradId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kafic).WithMany().HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Kafic>(e =>
        {
            e.Property(x => x.Naziv).IsRequired().HasMaxLength(100);
            e.Property(x => x.Opis).HasMaxLength(1000);
            e.Property(x => x.Adresa).IsRequired().HasMaxLength(150);
            e.Property(x => x.Telefon).IsRequired().HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(100);
            e.HasIndex(x => x.Naziv);
            e.HasOne(x => x.Grad).WithMany().HasForeignKey(x => x.GradId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<KaficSlika>(e =>
        {
            e.Property(x => x.Slika).IsRequired();
            e.HasOne(x => x.Kafic).WithMany(x => x.Galerija).HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RadnoVrijeme>(e =>
        {
            e.HasIndex(x => new { x.KaficId, x.DanUSedmici }).IsUnique();
            e.HasOne(x => x.Kafic).WithMany(x => x.RadnoVrijeme).HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Sto>(e =>
        {
            e.Property(x => x.Oznaka).IsRequired().HasMaxLength(10);
            e.HasIndex(x => new { x.KaficId, x.Oznaka }).IsUnique();
            e.HasOne(x => x.Kafic).WithMany(x => x.Stolovi).HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Zona).WithMany().HasForeignKey(x => x.ZonaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.OblikStola).WithMany().HasForeignKey(x => x.OblikStolaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ZauzetostStola>(e =>
        {
            e.HasIndex(x => new { x.StoId, x.Datum });
            e.HasOne(x => x.Sto).WithMany(x => x.EvidencijaZauzetosti).HasForeignKey(x => x.StoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Rezervacija>(e =>
        {
            e.Property(x => x.Sifra).IsRequired().HasMaxLength(20);
            e.Property(x => x.Napomena).HasMaxLength(300);
            e.Property(x => x.RazlogOdbijanja).HasMaxLength(300);
            e.Property(x => x.Status).HasConversion<int>();
            e.HasIndex(x => x.Sifra).IsUnique();
            e.HasIndex(x => new { x.StoId, x.Pocetak, x.Kraj });
            e.HasIndex(x => new { x.KorisnikId, x.Status });
            e.HasOne(x => x.Korisnik).WithMany(x => x.Rezervacije).HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sto).WithMany(x => x.Rezervacije).HasForeignKey(x => x.StoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RazlogOtkazivanja).WithMany().HasForeignKey(x => x.RazlogOtkazivanjaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RezervacijaHistorija>(e =>
        {
            e.Property(x => x.Napomena).HasMaxLength(300);
            e.Property(x => x.StariStatus).HasConversion<int?>();
            e.Property(x => x.NoviStatus).HasConversion<int>();
            e.HasOne(x => x.Rezervacija).WithMany(x => x.Historija).HasForeignKey(x => x.RezervacijaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.IzvrsioKorisnik).WithMany().HasForeignKey(x => x.IzvrsioKorisnikId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Recenzija>(e =>
        {
            e.Property(x => x.Komentar).HasMaxLength(500);
            e.HasIndex(x => x.RezervacijaId).IsUnique();
            e.HasOne(x => x.Rezervacija).WithOne(x => x.Recenzija).HasForeignKey<Recenzija>(x => x.RezervacijaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kafic).WithMany(x => x.Recenzije).HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Recenzija_Ocjena", "[Ocjena] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_Recenzija_OcjenaUsluga", "[OcjenaUsluga] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_Recenzija_OcjenaAtmosfera", "[OcjenaAtmosfera] BETWEEN 1 AND 5");
            });
        });

        b.Entity<OmiljeniKafic>(e =>
        {
            e.HasIndex(x => new { x.KorisnikId, x.KaficId }).IsUnique();
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kafic).WithMany().HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PregledKafica>(e =>
        {
            e.HasIndex(x => new { x.KorisnikId, x.Datum });
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kafic).WithMany().HasForeignKey(x => x.KaficId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Notifikacija>(e =>
        {
            e.Property(x => x.Naslov).IsRequired().HasMaxLength(100);
            e.Property(x => x.Tekst).IsRequired().HasMaxLength(500);
            e.HasIndex(x => new { x.KorisnikId, x.Procitana });
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Rezervacija).WithMany().HasForeignKey(x => x.RezervacijaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PreporukaModel>(e =>
        {
            e.ToTable("PreporukeModeli");
            e.HasIndex(x => new { x.Aktivan, x.DatumTreniranja });
            e.HasOne(x => x.PokrenuoKorisnik).WithMany().HasForeignKey(x => x.PokrenuoKorisnikId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<OpozvaniToken>(e =>
        {
            e.Property(x => x.Jti).IsRequired().HasMaxLength(64);
            e.HasIndex(x => x.Jti).IsUnique();
            e.HasOne(x => x.Korisnik).WithMany().HasForeignKey(x => x.KorisnikId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
