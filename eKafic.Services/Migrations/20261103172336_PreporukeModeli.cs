using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eKafic.Services.Migrations
{
    /// <inheritdoc />
    public partial class PreporukeModeli : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PreporukeModeli",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatumTreniranja = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BrojKorisnika = table.Column<int>(type: "int", nullable: false),
                    BrojKafica = table.Column<int>(type: "int", nullable: false),
                    BrojInterakcija = table.Column<int>(type: "int", nullable: false),
                    BrojFaktora = table.Column<int>(type: "int", nullable: false),
                    BrojIteracija = table.Column<int>(type: "int", nullable: false),
                    Rmse = table.Column<double>(type: "float", nullable: false),
                    Mae = table.Column<double>(type: "float", nullable: false),
                    RmseProsjek = table.Column<double>(type: "float", nullable: false),
                    TrajanjeMs = table.Column<int>(type: "int", nullable: false),
                    Aktivan = table.Column<bool>(type: "bit", nullable: false),
                    Model = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    PokrenuoKorisnikId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreporukeModeli", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreporukeModeli_Korisnici_PokrenuoKorisnikId",
                        column: x => x.PokrenuoKorisnikId,
                        principalTable: "Korisnici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PreporukeModeli_Aktivan_DatumTreniranja",
                table: "PreporukeModeli",
                columns: new[] { "Aktivan", "DatumTreniranja" });

            migrationBuilder.CreateIndex(
                name: "IX_PreporukeModeli_PokrenuoKorisnikId",
                table: "PreporukeModeli",
                column: "PokrenuoKorisnikId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PreporukeModeli");
        }
    }
}
