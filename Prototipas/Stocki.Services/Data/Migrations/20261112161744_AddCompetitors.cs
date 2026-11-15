using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Stocki.Services.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompetitors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyCompetitors",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompetitorId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyCompetitors", x => new { x.CompanyId, x.CompetitorId });
                    table.ForeignKey(
                        name: "FK_CompanyCompetitors_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyCompetitors_Companies_CompetitorId",
                        column: x => x.CompetitorId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Companies",
                columns: new[] { "Id", "LastFetchedAt", "Name", "SearchQuery", "Ticker" },
                values: new object[,]
                {
                    { 8, null, "AMD", "AMD AND (stock OR shares OR earnings OR investors OR AMD)", "AMD" },
                    { 9, null, "Intel", "Intel AND (stock OR shares OR earnings OR investors OR INTC)", "INTC" },
                    { 10, null, "Rivian", "Rivian AND (stock OR shares OR earnings OR investors OR RIVN)", "RIVN" }
                });

            migrationBuilder.InsertData(
                table: "CompanyCompetitors",
                columns: new[] { "CompanyId", "CompetitorId" },
                values: new object[,]
                {
                    { 1, 2 },
                    { 1, 6 },
                    { 2, 1 },
                    { 2, 5 },
                    { 2, 6 },
                    { 5, 2 },
                    { 5, 6 },
                    { 6, 1 },
                    { 6, 2 },
                    { 6, 5 },
                    { 6, 7 },
                    { 7, 6 },
                    { 3, 8 },
                    { 3, 9 },
                    { 4, 10 },
                    { 8, 3 },
                    { 8, 9 },
                    { 9, 3 },
                    { 9, 8 },
                    { 10, 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyCompetitors_CompetitorId",
                table: "CompanyCompetitors",
                column: "CompetitorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyCompetitors");

            migrationBuilder.DeleteData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 10);
        }
    }
}
