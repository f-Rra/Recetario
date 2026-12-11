using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class RubroDeIngrediente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rubro",
                table: "Ingredientes",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredientes_Rubro",
                table: "Ingredientes",
                sql: "Rubro IS NULL OR Rubro IN (1, 2, 3, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredientes_Rubro",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "Rubro",
                table: "Ingredientes");
        }
    }
}
