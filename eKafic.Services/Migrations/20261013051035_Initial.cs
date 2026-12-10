using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eKafic.Services.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Drzave",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drzave", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ObliciStola",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObliciStola", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pogodnosti",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pogodnosti", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RazloziOtkazivanja",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RazloziOtkazivanja", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Uloge",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uloge", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Zone",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zone", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gradovi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DrzavaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gradovi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gradovi_Drzave_DrzavaId",
                        column: x => x.DrzavaId,
                        principalTable: "Drzave",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kafici",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Opis = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Adresa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    GradId = table.Column<int>(type: "int", nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Slika = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    Aktivan = table.Column<bool>(type: "bit", nullable: false),
                    DatumKreiranja = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kafici", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kafici_Gradovi_GradId",
                        column: x => x.GradId,
                        principalTable: "Gradovi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KaficiPogodnosti",
                columns: table => new
                {
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    PogodnostId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KaficiPogodnosti", x => new { x.KaficId, x.PogodnostId });
                    table.ForeignKey(
                        name: "FK_KaficiPogodnosti_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KaficiPogodnosti_Pogodnosti_PogodnostId",
                        column: x => x.PogodnostId,
                        principalTable: "Pogodnosti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KaficiSlike",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    Slika = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    DatumDodavanja = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KaficiSlike", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KaficiSlike_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Korisnici",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ime = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Prezime = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    KorisnickoIme = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    LozinkaHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LozinkaSalt = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slika = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    GradId = table.Column<int>(type: "int", nullable: true),
                    Aktivan = table.Column<bool>(type: "bit", nullable: false),
                    DatumRegistracije = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResetKodHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ResetKodIstice = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KaficId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Korisnici", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Korisnici_Gradovi_GradId",
                        column: x => x.GradId,
                        principalTable: "Gradovi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Korisnici_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RadnaVremena",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    DanUSedmici = table.Column<int>(type: "int", nullable: false),
                    OtvaraMinuta = table.Column<int>(type: "int", nullable: false),
                    ZatvaraMinuta = table.Column<int>(type: "int", nullable: false),
                    Zatvoreno = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadnaVremena", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RadnaVremena_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Stolovi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    ZonaId = table.Column<int>(type: "int", nullable: false),
                    OblikStolaId = table.Column<int>(type: "int", nullable: false),
                    Oznaka = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    BrojMjesta = table.Column<int>(type: "int", nullable: false),
                    PozicijaX = table.Column<double>(type: "float", nullable: false),
                    PozicijaY = table.Column<double>(type: "float", nullable: false),
                    Aktivan = table.Column<bool>(type: "bit", nullable: false),
                    TrenutnoZauzet = table.Column<bool>(type: "bit", nullable: false),
                    ZauzetOd = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stolovi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Stolovi_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Stolovi_ObliciStola_OblikStolaId",
                        column: x => x.OblikStolaId,
                        principalTable: "ObliciStola",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Stolovi_Zone_ZonaId",
                        column: x => x.ZonaId,
                        principalTable: "Zone",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KorisniciUloge",
                columns: table => new
                {
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    UlogaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KorisniciUloge", x => new { x.KorisnikId, x.UlogaId });
                    table.ForeignKey(
                        name: "FK_KorisniciUloge_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KorisniciUloge_Uloge_UlogaId",
                        column: x => x.UlogaId,
                        principalTable: "Uloge",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OmiljeniKafici",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    DatumDodavanja = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OmiljeniKafici", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OmiljeniKafici_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OmiljeniKafici_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OpozvaniTokeni",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Jti = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    Istice = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpozvaniTokeni", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpozvaniTokeni_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PreglediKafica",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreglediKafica", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreglediKafica_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreglediKafica_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Rezervacije",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Sifra = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    StoId = table.Column<int>(type: "int", nullable: false),
                    Pocetak = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kraj = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BrojOsoba = table.Column<int>(type: "int", nullable: false),
                    Napomena = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DatumKreiranja = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RazlogOdbijanja = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RazlogOtkazivanjaId = table.Column<int>(type: "int", nullable: true),
                    PodsjetnikPoslan = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rezervacije", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rezervacije_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rezervacije_RazloziOtkazivanja_RazlogOtkazivanjaId",
                        column: x => x.RazlogOtkazivanjaId,
                        principalTable: "RazloziOtkazivanja",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rezervacije_Stolovi_StoId",
                        column: x => x.StoId,
                        principalTable: "Stolovi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ZauzetostiStolova",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StoId = table.Column<int>(type: "int", nullable: false),
                    Zauzet = table.Column<bool>(type: "bit", nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KorisnikId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZauzetostiStolova", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZauzetostiStolova_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ZauzetostiStolova_Stolovi_StoId",
                        column: x => x.StoId,
                        principalTable: "Stolovi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifikacije",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    Naslov = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tekst = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Procitana = table.Column<bool>(type: "bit", nullable: false),
                    RezervacijaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifikacije", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifikacije_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifikacije_Rezervacije_RezervacijaId",
                        column: x => x.RezervacijaId,
                        principalTable: "Rezervacije",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Recenzije",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RezervacijaId = table.Column<int>(type: "int", nullable: false),
                    KorisnikId = table.Column<int>(type: "int", nullable: false),
                    KaficId = table.Column<int>(type: "int", nullable: false),
                    Ocjena = table.Column<int>(type: "int", nullable: false),
                    OcjenaUsluga = table.Column<int>(type: "int", nullable: false),
                    OcjenaAtmosfera = table.Column<int>(type: "int", nullable: false),
                    Komentar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recenzije", x => x.Id);
                    table.CheckConstraint("CK_Recenzija_Ocjena", "[Ocjena] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Recenzija_OcjenaAtmosfera", "[OcjenaAtmosfera] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Recenzija_OcjenaUsluga", "[OcjenaUsluga] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Recenzije_Kafici_KaficId",
                        column: x => x.KaficId,
                        principalTable: "Kafici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recenzije_Korisnici_KorisnikId",
                        column: x => x.KorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recenzije_Rezervacije_RezervacijaId",
                        column: x => x.RezervacijaId,
                        principalTable: "Rezervacije",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RezervacijeHistorija",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RezervacijaId = table.Column<int>(type: "int", nullable: false),
                    StariStatus = table.Column<int>(type: "int", nullable: true),
                    NoviStatus = table.Column<int>(type: "int", nullable: false),
                    IzvrsioKorisnikId = table.Column<int>(type: "int", nullable: true),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Napomena = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RezervacijeHistorija", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RezervacijeHistorija_Korisnici_IzvrsioKorisnikId",
                        column: x => x.IzvrsioKorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RezervacijeHistorija_Rezervacije_RezervacijaId",
                        column: x => x.RezervacijaId,
                        principalTable: "Rezervacije",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Drzave_Naziv",
                table: "Drzave",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gradovi_DrzavaId_Naziv",
                table: "Gradovi",
                columns: new[] { "DrzavaId", "Naziv" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kafici_GradId",
                table: "Kafici",
                column: "GradId");

            migrationBuilder.CreateIndex(
                name: "IX_Kafici_Naziv",
                table: "Kafici",
                column: "Naziv");

            migrationBuilder.CreateIndex(
                name: "IX_KaficiPogodnosti_PogodnostId",
                table: "KaficiPogodnosti",
                column: "PogodnostId");

            migrationBuilder.CreateIndex(
                name: "IX_KaficiSlike_KaficId",
                table: "KaficiSlike",
                column: "KaficId");

            migrationBuilder.CreateIndex(
                name: "IX_Korisnici_Email",
                table: "Korisnici",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Korisnici_GradId",
                table: "Korisnici",
                column: "GradId");

            migrationBuilder.CreateIndex(
                name: "IX_Korisnici_KaficId",
                table: "Korisnici",
                column: "KaficId");

            migrationBuilder.CreateIndex(
                name: "IX_Korisnici_KorisnickoIme",
                table: "Korisnici",
                column: "KorisnickoIme",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KorisniciUloge_UlogaId",
                table: "KorisniciUloge",
                column: "UlogaId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifikacije_KorisnikId_Procitana",
                table: "Notifikacije",
                columns: new[] { "KorisnikId", "Procitana" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifikacije_RezervacijaId",
                table: "Notifikacije",
                column: "RezervacijaId");

            migrationBuilder.CreateIndex(
                name: "IX_ObliciStola_Naziv",
                table: "ObliciStola",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OmiljeniKafici_KaficId",
                table: "OmiljeniKafici",
                column: "KaficId");

            migrationBuilder.CreateIndex(
                name: "IX_OmiljeniKafici_KorisnikId_KaficId",
                table: "OmiljeniKafici",
                columns: new[] { "KorisnikId", "KaficId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpozvaniTokeni_Jti",
                table: "OpozvaniTokeni",
                column: "Jti",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpozvaniTokeni_KorisnikId",
                table: "OpozvaniTokeni",
                column: "KorisnikId");

            migrationBuilder.CreateIndex(
                name: "IX_Pogodnosti_Naziv",
                table: "Pogodnosti",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PreglediKafica_KaficId",
                table: "PreglediKafica",
                column: "KaficId");

            migrationBuilder.CreateIndex(
                name: "IX_PreglediKafica_KorisnikId_Datum",
                table: "PreglediKafica",
                columns: new[] { "KorisnikId", "Datum" });

            migrationBuilder.CreateIndex(
                name: "IX_RadnaVremena_KaficId_DanUSedmici",
                table: "RadnaVremena",
                columns: new[] { "KaficId", "DanUSedmici" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RazloziOtkazivanja_Naziv",
                table: "RazloziOtkazivanja",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recenzije_KaficId",
                table: "Recenzije",
                column: "KaficId");

            migrationBuilder.CreateIndex(
                name: "IX_Recenzije_KorisnikId",
                table: "Recenzije",
                column: "KorisnikId");

            migrationBuilder.CreateIndex(
                name: "IX_Recenzije_RezervacijaId",
                table: "Recenzije",
                column: "RezervacijaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rezervacije_KorisnikId_Status",
                table: "Rezervacije",
                columns: new[] { "KorisnikId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Rezervacije_RazlogOtkazivanjaId",
                table: "Rezervacije",
                column: "RazlogOtkazivanjaId");

            migrationBuilder.CreateIndex(
                name: "IX_Rezervacije_Sifra",
                table: "Rezervacije",
                column: "Sifra",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rezervacije_StoId_Pocetak_Kraj",
                table: "Rezervacije",
                columns: new[] { "StoId", "Pocetak", "Kraj" });

            migrationBuilder.CreateIndex(
                name: "IX_RezervacijeHistorija_IzvrsioKorisnikId",
                table: "RezervacijeHistorija",
                column: "IzvrsioKorisnikId");

            migrationBuilder.CreateIndex(
                name: "IX_RezervacijeHistorija_RezervacijaId",
                table: "RezervacijeHistorija",
                column: "RezervacijaId");

            migrationBuilder.CreateIndex(
                name: "IX_Stolovi_KaficId_Oznaka",
                table: "Stolovi",
                columns: new[] { "KaficId", "Oznaka" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stolovi_OblikStolaId",
                table: "Stolovi",
                column: "OblikStolaId");

            migrationBuilder.CreateIndex(
                name: "IX_Stolovi_ZonaId",
                table: "Stolovi",
                column: "ZonaId");

            migrationBuilder.CreateIndex(
                name: "IX_Uloge_Naziv",
                table: "Uloge",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ZauzetostiStolova_KorisnikId",
                table: "ZauzetostiStolova",
                column: "KorisnikId");

            migrationBuilder.CreateIndex(
                name: "IX_ZauzetostiStolova_StoId_Datum",
                table: "ZauzetostiStolova",
                columns: new[] { "StoId", "Datum" });

            migrationBuilder.CreateIndex(
                name: "IX_Zone_Naziv",
                table: "Zone",
                column: "Naziv",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KaficiPogodnosti");

            migrationBuilder.DropTable(
                name: "KaficiSlike");

            migrationBuilder.DropTable(
                name: "KorisniciUloge");

            migrationBuilder.DropTable(
                name: "Notifikacije");

            migrationBuilder.DropTable(
                name: "OmiljeniKafici");

            migrationBuilder.DropTable(
                name: "OpozvaniTokeni");

            migrationBuilder.DropTable(
                name: "PreglediKafica");

            migrationBuilder.DropTable(
                name: "RadnaVremena");

            migrationBuilder.DropTable(
                name: "Recenzije");

            migrationBuilder.DropTable(
                name: "RezervacijeHistorija");

            migrationBuilder.DropTable(
                name: "ZauzetostiStolova");

            migrationBuilder.DropTable(
                name: "Pogodnosti");

            migrationBuilder.DropTable(
                name: "Uloge");

            migrationBuilder.DropTable(
                name: "Rezervacije");

            migrationBuilder.DropTable(
                name: "Korisnici");

            migrationBuilder.DropTable(
                name: "RazloziOtkazivanja");

            migrationBuilder.DropTable(
                name: "Stolovi");

            migrationBuilder.DropTable(
                name: "Kafici");

            migrationBuilder.DropTable(
                name: "ObliciStola");

            migrationBuilder.DropTable(
                name: "Zone");

            migrationBuilder.DropTable(
                name: "Gradovi");

            migrationBuilder.DropTable(
                name: "Drzave");
        }
    }
}
