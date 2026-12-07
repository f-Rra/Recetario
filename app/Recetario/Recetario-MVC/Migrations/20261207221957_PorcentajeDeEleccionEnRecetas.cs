using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class PorcentajeDeEleccionEnRecetas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PorcentajeEleccion",
                table: "Recetas",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Recetas_PorcentajeEleccion",
                table: "Recetas",
                sql: "PorcentajeEleccion IS NULL OR (PorcentajeEleccion BETWEEN 1 AND 100)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Recetas_PorcentajeEleccion",
                table: "Recetas");

            migrationBuilder.DropColumn(
                name: "PorcentajeEleccion",
                table: "Recetas");
        }
    }
}
