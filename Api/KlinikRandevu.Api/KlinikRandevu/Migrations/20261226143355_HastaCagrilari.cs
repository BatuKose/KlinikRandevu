using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KlinikRandevu.Migrations
{
    /// <inheritdoc />
    public partial class HastaCagrilari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HastaCagrilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MuayeneId = table.Column<int>(type: "int", nullable: false),
                    PolNo = table.Column<int>(type: "int", nullable: false),
                    DoktorNo = table.Column<int>(type: "int", nullable: false),
                    KatNo = table.Column<int>(type: "int", nullable: true),
                    SiraNo = table.Column<int>(type: "int", nullable: false),
                    CagriNo = table.Column<int>(type: "int", nullable: false),
                    CagrilmaZamani = table.Column<DateTime>(type: "datetime", nullable: false),
                    CagiranUserId = table.Column<int>(type: "int", nullable: true),
                    Gelmedi = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    GelmediZamani = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HastaCagrilari", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "Patients",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 26, 17, 33, 55, 243, DateTimeKind.Local).AddTicks(9292));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 1,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 26, 17, 33, 55, 244, DateTimeKind.Local).AddTicks(8229));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 2,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 26, 17, 33, 55, 244, DateTimeKind.Local).AddTicks(8236));

            migrationBuilder.CreateIndex(
                name: "IX_HastaCagrilari_CagrilmaZamani",
                table: "HastaCagrilari",
                column: "CagrilmaZamani");

            migrationBuilder.CreateIndex(
                name: "IX_HastaCagrilari_MuayeneId",
                table: "HastaCagrilari",
                column: "MuayeneId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HastaCagrilari");

            migrationBuilder.UpdateData(
                table: "Patients",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 26, 16, 32, 39, 171, DateTimeKind.Local).AddTicks(1687));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 1,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 26, 16, 32, 39, 173, DateTimeKind.Local).AddTicks(1203));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 2,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 26, 16, 32, 39, 173, DateTimeKind.Local).AddTicks(1217));
        }
    }
}
