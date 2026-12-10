using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eKafic.Services.Migrations
{
    /// <inheritdoc />
    public partial class PreporukaProsjekOcjena : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "ProsjekOcjena",
                table: "PreporukeModeli",
                type: "float",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProsjekOcjena",
                table: "PreporukeModeli");
        }
    }
}
