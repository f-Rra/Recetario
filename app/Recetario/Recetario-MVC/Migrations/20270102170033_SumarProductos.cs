using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class SumarProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdSubrubro",
                table: "Ingredientes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UsaEnRecetas",
                table: "Ingredientes",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredientes_IdSubrubro",
                table: "Ingredientes",
                column: "IdSubrubro");

            migrationBuilder.AddForeignKey(
                name: "FK_Ingredientes_Subrubros_IdSubrubro",
                table: "Ingredientes",
                column: "IdSubrubro",
                principalTable: "Subrubros",
                principalColumn: "IdSubrubro",
                onDelete: ReferentialAction.Restrict);

            // Lo que ya estaba cargado se lista donde está su primer artículo
            migrationBuilder.Sql("""
                UPDATE i SET IdSubrubro = a.IdSubrubro
                FROM Ingredientes i
                CROSS APPLY (SELECT TOP 1 IdSubrubro FROM Articulos
                             WHERE IdIngrediente = i.IdIngrediente
                             ORDER BY Activo DESC, Orden, IdArticulo) a
                """);

            // Y lo que no se cocina sale de cocina, salvo que alguna receta ya lo lleve
            migrationBuilder.Sql("""
                UPDATE i SET UsaEnRecetas = 0
                FROM Ingredientes i
                JOIN Subrubros s ON s.IdSubrubro = i.IdSubrubro
                JOIN Rubros r ON r.IdRubro = s.IdRubro
                WHERE r.Nombre IN (N'Descartables', N'Limpieza', N'Golosinas', N'Bebidas')
                  AND NOT EXISTS (SELECT 1 FROM IngredientesReceta x WHERE x.IdIngrediente = i.IdIngrediente)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ingredientes_Subrubros_IdSubrubro",
                table: "Ingredientes");

            migrationBuilder.DropIndex(
                name: "IX_Ingredientes_IdSubrubro",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "IdSubrubro",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "UsaEnRecetas",
                table: "Ingredientes");
        }
    }
}
