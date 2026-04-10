using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFiling.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Applications",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "Applications");
        }
    }
}
