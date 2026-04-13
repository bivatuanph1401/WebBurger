using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace hamburger.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBurgerTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCombo",
                table: "Burgers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsNew",
                table: "Burgers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCombo",
                table: "Burgers");

            migrationBuilder.DropColumn(
                name: "IsNew",
                table: "Burgers");
        }
    }
}
