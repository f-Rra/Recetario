using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class SinConfirmacionDeComandas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas");

            // Los borradores sin confirmar ahora son comandas pendientes de entrega
            migrationBuilder.Sql("UPDATE Comandas SET Estado = 2 WHERE Estado = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas",
                sql: "Estado IN (2, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas",
                sql: "Estado IN (1, 2, 3)");
        }
    }
}
