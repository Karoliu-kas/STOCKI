using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Stocki.Services.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Ticker = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                    SearchQuery = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    LastFetchedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Username = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false, collation: "NOCASE"),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Articles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Url = table.Column<string>(type: "TEXT", nullable: false),
                    SourceName = table.Column<string>(type: "TEXT", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Summary = table.Column<string>(type: "TEXT", nullable: false),
                    Sentiment = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    ImportanceScore = table.Column<int>(type: "INTEGER", nullable: false),
                    AnalyzedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Articles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Articles_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserCompanies",
                columns: table => new
                {
                    FollowedCompaniesId = table.Column<int>(type: "INTEGER", nullable: false),
                    FollowersId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserCompanies", x => new { x.FollowedCompaniesId, x.FollowersId });
                    table.ForeignKey(
                        name: "FK_UserCompanies_Companies_FollowedCompaniesId",
                        column: x => x.FollowedCompaniesId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserCompanies_Users_FollowersId",
                        column: x => x.FollowersId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Companies",
                columns: new[] { "Id", "LastFetchedAt", "Name", "SearchQuery", "Ticker" },
                values: new object[,]
                {
                    { 1, null, "Apple", "Apple AND (stock OR shares OR earnings OR investors OR AAPL)", "AAPL" },
                    { 2, null, "Microsoft", "Microsoft AND (stock OR shares OR earnings OR investors OR MSFT)", "MSFT" },
                    { 3, null, "Nvidia", "Nvidia AND (stock OR shares OR earnings OR investors OR NVDA)", "NVDA" },
                    { 4, null, "Tesla", "Tesla AND (stock OR shares OR earnings OR investors OR TSLA)", "TSLA" },
                    { 5, null, "Amazon", "Amazon AND (stock OR shares OR earnings OR investors OR AMZN)", "AMZN" },
                    { 6, null, "Alphabet (Google)", "(Alphabet OR Google) AND (stock OR shares OR earnings OR investors OR GOOGL)", "GOOGL" },
                    { 7, null, "Meta", "(Meta OR Facebook) AND (stock OR shares OR earnings OR investors OR META)", "META" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articles_CompanyId_PublishedAt",
                table: "Articles",
                columns: new[] { "CompanyId", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Articles_CompanyId_Url",
                table: "Articles",
                columns: new[] { "CompanyId", "Url" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserCompanies_FollowersId",
                table: "UserCompanies",
                column: "FollowersId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Articles");

            migrationBuilder.DropTable(
                name: "UserCompanies");

            migrationBuilder.DropTable(
                name: "Companies");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
