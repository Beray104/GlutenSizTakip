using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlutenSizTakip.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class TakviyeTakibi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Takviyeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Doz = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Saat = table.Column<TimeSpan>(type: "time", nullable: true),
                    BaslangicTarihi = table.Column<DateTime>(type: "date", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    Not = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Takviyeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TakviyeAlimlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TakviyeId = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TakviyeAlimlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TakviyeAlimlari_Takviyeler_TakviyeId",
                        column: x => x.TakviyeId,
                        principalTable: "Takviyeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TakviyeAlimlari_TakviyeId_Tarih",
                table: "TakviyeAlimlari",
                columns: new[] { "TakviyeId", "Tarih" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TakviyeAlimlari");

            migrationBuilder.DropTable(
                name: "Takviyeler");
        }
    }
}
