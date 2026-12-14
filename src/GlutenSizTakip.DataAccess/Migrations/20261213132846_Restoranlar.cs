using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlutenSizTakip.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class Restoranlar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Restoranlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Semt = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    MutfakTuru = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    GlutensizIddiasi = table.Column<bool>(type: "bit", nullable: false),
                    AyriHazirlikAlani = table.Column<int>(type: "int", nullable: false),
                    AyriFritoz = table.Column<int>(type: "int", nullable: false),
                    BilgiliPersonel = table.Column<int>(type: "int", nullable: false),
                    Sertifika = table.Column<int>(type: "int", nullable: false),
                    Not = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Restoranlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestoranYorumlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RestoranId = table.Column<int>(type: "int", nullable: false),
                    Yazar = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Tarih = table.Column<DateTime>(type: "date", nullable: false),
                    Puan = table.Column<int>(type: "int", nullable: false),
                    Metin = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SemptomYasandi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestoranYorumlari", x => x.Id);
                    table.CheckConstraint("CK_RestoranYorumlari_Puan", "[Puan] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_RestoranYorumlari_Restoranlar_RestoranId",
                        column: x => x.RestoranId,
                        principalTable: "Restoranlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestoranYorumlari_RestoranId",
                table: "RestoranYorumlari",
                column: "RestoranId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestoranYorumlari");

            migrationBuilder.DropTable(
                name: "Restoranlar");
        }
    }
}
