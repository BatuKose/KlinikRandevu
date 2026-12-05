using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KlinikRandevu.Migrations
{
    /// <inheritdoc />
    public partial class UserSeedDuzeltme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Patients",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 5, 20, 50, 58, 370, DateTimeKind.Local).AddTicks(9239));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 1,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 5, 20, 50, 58, 371, DateTimeKind.Local).AddTicks(7701));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 2,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 5, 20, 50, 58, 371, DateTimeKind.Local).AddTicks(7707));

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "UserID",
                keyValue: 1,
                columns: new[] { "CepTelefon", "KimlikNumarasi", "personel" },
                values: new object[] { "+905111111111", "11111111111", true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Patients",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 5, 20, 44, 12, 676, DateTimeKind.Local).AddTicks(7495));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 1,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 5, 20, 44, 12, 677, DateTimeKind.Local).AddTicks(6136));

            migrationBuilder.UpdateData(
                table: "parametreler",
                keyColumn: "Id",
                keyValue: 2,
                column: "OlusturmaTarihi",
                value: new DateTime(2026, 12, 5, 20, 44, 12, 677, DateTimeKind.Local).AddTicks(6148));

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "UserID",
                keyValue: 1,
                columns: new[] { "CepTelefon", "KimlikNumarasi", "personel" },
                values: new object[] { "5111111111", "1111111111", false });
        }
    }
}
