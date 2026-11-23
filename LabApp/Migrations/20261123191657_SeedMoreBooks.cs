using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LabApp.Migrations
{
    /// <inheritdoc />
    public partial class SeedMoreBooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Books",
                columns: new[] { "Id", "Author", "Isbn", "NumPages", "Price", "PublicationDate", "Title" },
                values: new object[,]
                {
                    { 4, "Andrzej Sapkowski", "978-83-7578-063-5", 332, 42.90m, new DateTime(1993, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Ostatnie życzenie" },
                    { 5, "Andrzej Sapkowski", "978-83-7578-064-2", 400, 45.00m, new DateTime(1992, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Miecz przeznaczenia" },
                    { 6, "Andrzej Sapkowski", "978-83-7578-065-9", 340, 43.50m, new DateTime(1994, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Krew elfów" },
                    { 7, "Stanisław Lem", "978-83-08-06536-5", 224, 36.00m, new DateTime(1964, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Bajki robotów" },
                    { 8, "Stanisław Lem", "978-83-08-06537-2", 240, 38.50m, new DateTime(1964, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Niezwyciężony" },
                    { 9, "Stanisław Lem", "978-83-08-06538-9", 312, 41.00m, new DateTime(1957, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Dzienniki gwiazdowe" },
                    { 10, "Fiodor Dostojewski", "978-83-240-1234-3", 544, 34.90m, new DateTime(1866, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Zbrodnia i kara" },
                    { 11, "George Orwell", "978-83-240-1235-0", 328, 37.90m, new DateTime(1949, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Rok 1984" },
                    { 12, "Frank Herbert", "978-83-240-1236-7", 672, 59.90m, new DateTime(1965, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "Diuna" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 12);
        }
    }
}
