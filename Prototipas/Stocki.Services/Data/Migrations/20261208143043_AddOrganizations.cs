using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Stocki.Services.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserCompanies");

            migrationBuilder.DropIndex(
                name: "IX_Articles_CompanyId_PublishedAt",
                table: "Articles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_CompanyId_Url",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "LastFetchedAt",
                table: "Companies");

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Users",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "Articles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    MinImportanceScore = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationCompanies",
                columns: table => new
                {
                    OrganizationId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    LastFetchedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationCompanies", x => new { x.OrganizationId, x.CompanyId });
                    table.ForeignKey(
                        name: "FK_OrganizationCompanies_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrganizationCompanies_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Organizations",
                columns: new[] { "Id", "MinImportanceScore", "Name" },
                values: new object[,]
                {
                    { 1, 1, "Investavimo klubas VU" },
                    { 2, 1, "Kauno investuotojai" }
                });

            migrationBuilder.InsertData(
                table: "OrganizationCompanies",
                columns: new[] { "CompanyId", "OrganizationId", "LastFetchedAt" },
                values: new object[,]
                {
                    { 1, 1, null },
                    { 2, 1, null },
                    { 3, 1, null },
                    { 1, 2, null },
                    { 4, 2, null },
                    { 5, 2, null }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "OrganizationId", "PasswordHash", "Role", "Username" },
                values: new object[,]
                {
                    { 1, 1, "AQAAAAIAAYagAAAAEEZU59VDEwL4Xrz4shiYDEiw81GZRWrDbbRJlcvjD/6jNPOjaAz+eK2qOuH3uxub7g==", "Admin", "vu-admin" },
                    { 2, 1, "AQAAAAIAAYagAAAAEHLG/eTwgrtiz9hBItSYZMaue2R8G1WESL8B1aQiDAtN1fdJY9D4kilykhPLLEqkow==", "Viewer", "vu-viewer" },
                    { 3, 2, "AQAAAAIAAYagAAAAEPN3GhUhRQiyqe7Vb7LHbfOlMkVXJtag0VueNVvMlF1CJU+FT+KYHTI1ZuQiZk2rrw==", "Admin", "kaunas-admin" },
                    { 4, 2, "AQAAAAIAAYagAAAAEMq6SABczMqk5RqeU/hwfTIPAvZ4s4ZNTh+ZqoGN8jrJjMtUjeBV5nQYZo1HcVMI1A==", "Viewer", "kaunas-viewer" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_OrganizationId",
                table: "Users",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Articles_CompanyId",
                table: "Articles",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Articles_OrganizationId_CompanyId_PublishedAt",
                table: "Articles",
                columns: new[] { "OrganizationId", "CompanyId", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Articles_OrganizationId_CompanyId_Url",
                table: "Articles",
                columns: new[] { "OrganizationId", "CompanyId", "Url" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationCompanies_CompanyId",
                table: "OrganizationCompanies",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_Organizations_OrganizationId",
                table: "Articles",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Organizations_OrganizationId",
                table: "Users",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_Organizations_OrganizationId",
                table: "Articles");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Organizations_OrganizationId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "OrganizationCompanies");

            migrationBuilder.DropTable(
                name: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_Users_OrganizationId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Articles_CompanyId",
                table: "Articles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_OrganizationId_CompanyId_PublishedAt",
                table: "Articles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_OrganizationId_CompanyId_Url",
                table: "Articles");

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Articles");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastFetchedAt",
                table: "Companies",
                type: "TEXT",
                nullable: true);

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

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 1,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 2,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 3,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 4,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 5,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 6,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 7,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 8,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 9,
                column: "LastFetchedAt",
                value: null);

            migrationBuilder.UpdateData(
                table: "Companies",
                keyColumn: "Id",
                keyValue: 10,
                column: "LastFetchedAt",
                value: null);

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
        }
    }
}
