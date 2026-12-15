using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProjektAWiMDDD.Migrations
{
    /// <inheritdoc />
    public partial class data_update : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 5);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "Description", "Equipment", "MuscleGroup", "Name" },
                values: new object[,]
                {
                    { 1, null, "Sztanga", 0, "Wyciskanie sztangi leżąc" },
                    { 2, null, "Sztanga", 2, "Przysiad ze sztangą" },
                    { 3, null, "Sztanga", 1, "Martwy ciąg" },
                    { 4, null, "Drążek", 1, "Podciąganie na drążku" },
                    { 5, null, null, 5, "Plank" }
                });
        }
    }
}
