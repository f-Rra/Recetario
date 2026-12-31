using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class ProveedorEnLugarDeRubro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingresos_Rubro",
                table: "Ingresos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredientes_Rubro",
                table: "Ingredientes");

            migrationBuilder.RenameColumn(
                name: "Rubro",
                table: "Ingresos",
                newName: "Proveedor");

            migrationBuilder.RenameColumn(
                name: "Rubro",
                table: "Ingredientes",
                newName: "Proveedor");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingresos_Proveedor",
                table: "Ingresos",
                sql: "Proveedor IN (1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredientes_Proveedor",
                table: "Ingredientes",
                sql: "Proveedor IS NULL OR Proveedor IN (1, 2, 3, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingresos_Proveedor",
                table: "Ingresos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredientes_Proveedor",
                table: "Ingredientes");

            migrationBuilder.RenameColumn(
                name: "Proveedor",
                table: "Ingresos",
                newName: "Rubro");

            migrationBuilder.RenameColumn(
                name: "Proveedor",
                table: "Ingredientes",
                newName: "Rubro");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingresos_Rubro",
                table: "Ingresos",
                sql: "Rubro IN (1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredientes_Rubro",
                table: "Ingredientes",
                sql: "Rubro IS NULL OR Rubro IN (1, 2, 3, 4)");
        }
    }
}
