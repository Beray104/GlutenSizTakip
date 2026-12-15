using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlutenSizTakip.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class MakaleDurumlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MakaleDurumlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MakaleKodu = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Favori = table.Column<bool>(type: "bit", nullable: false),
                    OkunmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MakaleDurumlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MakaleDurumlari_MakaleKodu",
                table: "MakaleDurumlari",
                column: "MakaleKodu",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MakaleDurumlari");
        }
    }
}
