using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlutenSizTakip.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SohbetGecmisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SohbetMesajlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Rol = table.Column<int>(type: "int", nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SohbetMesajlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SohbetMesajlari_Tarih",
                table: "SohbetMesajlari",
                column: "Tarih");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SohbetMesajlari");
        }
    }
}
