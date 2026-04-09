using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFiling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationNumbering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApplicationNumber",
                table: "Applications",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "Applications",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApplicationCounters",
                columns: table => new
                {
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationCounters", x => x.Year);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_ApplicationNumber",
                table: "Applications",
                column: "ApplicationNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationCounters");

            migrationBuilder.DropIndex(
                name: "IX_Applications_ApplicationNumber",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "ApplicationNumber",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "Applications");
        }
    }
}
