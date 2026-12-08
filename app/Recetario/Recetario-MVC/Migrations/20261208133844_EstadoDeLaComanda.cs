using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class EstadoDeLaComanda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Estado",
                table: "Comandas",
                type: "int",
                nullable: false,
                // Las comandas que ya existían se generaron cuando el stock bajaba al generar:
                // para el sistema ya están entregadas
                defaultValue: 3);

            // El 3 era solo para las filas existentes: una comanda nueva se decide al crearla
            migrationBuilder.AlterColumn<int>(
                name: "Estado",
                table: "Comandas",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 3);

            migrationBuilder.CreateIndex(
                name: "IX_Comandas_Estado_Fecha",
                table: "Comandas",
                columns: new[] { "Estado", "Fecha" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas",
                sql: "Estado IN (1, 2, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Comandas_Estado_Fecha",
                table: "Comandas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Comandas_Estado",
                table: "Comandas");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "Comandas");
        }
    }
}
