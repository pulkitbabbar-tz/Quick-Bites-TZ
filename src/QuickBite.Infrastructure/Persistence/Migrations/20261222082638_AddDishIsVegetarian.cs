using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuickBite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDishIsVegetarian : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sprint 2 upgrade of a live database (US-15 AC2): ADD COLUMN with DEFAULT false.
            // PostgreSQL fills every existing dish with false ("not vegetarian"); no row is rewritten or lost.
            migrationBuilder.AddColumn<bool>(
                name: "IsVegetarian",
                table: "Dishes",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsVegetarian",
                table: "Dishes");
        }
    }
}
