using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlutenSizTakip.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class KontrolTakvimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Tur = table.Column<int>(type: "int", nullable: false),
                    Baslangic = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Bitis = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Yer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Doktor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Not = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tamamlandi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.CheckConstraint("CK_Randevular_Zaman", "[Bitis] > [Baslangic]");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_Baslangic",
                table: "Randevular",
                column: "Baslangic");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Randevular");
        }
    }
}
