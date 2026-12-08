using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class CantidadEntregadaEnLosIngredientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CantidadEntregada",
                table: "IngredientesComanda",
                type: "decimal(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            // Las comandas ya entregadas descontaron lo pedido: eso es lo que se entregó
            migrationBuilder.Sql(
                "UPDATE ic SET ic.CantidadEntregada = ic.Cantidad " +
                "FROM IngredientesComanda ic JOIN Comandas c ON c.IdComanda = ic.IdComanda " +
                "WHERE c.Estado = 3");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IngredientesComanda_CantidadEntregada",
                table: "IngredientesComanda",
                sql: "CantidadEntregada IS NULL OR CantidadEntregada >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IngredientesComanda_CantidadEntregada",
                table: "IngredientesComanda");

            migrationBuilder.DropColumn(
                name: "CantidadEntregada",
                table: "IngredientesComanda");
        }
    }
}
