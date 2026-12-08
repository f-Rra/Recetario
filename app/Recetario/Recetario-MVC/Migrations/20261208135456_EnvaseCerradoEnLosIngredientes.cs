using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class EnvaseCerradoEnLosIngredientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TamanoEnvase",
                table: "Ingredientes",
                type: "decimal(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredientes_TamanoEnvase",
                table: "Ingredientes",
                sql: "TamanoEnvase IS NULL OR TamanoEnvase > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredientes_TamanoEnvase",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "TamanoEnvase",
                table: "Ingredientes");
        }
    }
}
