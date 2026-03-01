using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web_MS.Migrations
{
    /// <inheritdoc />
    public partial class FixAnomalieUserRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Projets",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateCreation",
                value: new DateTime(2025, 12, 23, 15, 53, 17, 758, DateTimeKind.Local).AddTicks(7095));

            migrationBuilder.UpdateData(
                table: "Projets",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateCreation",
                value: new DateTime(2025, 12, 23, 15, 53, 17, 761, DateTimeKind.Local).AddTicks(6969));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Projets",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateCreation",
                value: new DateTime(2025, 12, 23, 15, 52, 53, 748, DateTimeKind.Local).AddTicks(9239));

            migrationBuilder.UpdateData(
                table: "Projets",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateCreation",
                value: new DateTime(2025, 12, 23, 15, 52, 53, 751, DateTimeKind.Local).AddTicks(618));
        }
    }
}
