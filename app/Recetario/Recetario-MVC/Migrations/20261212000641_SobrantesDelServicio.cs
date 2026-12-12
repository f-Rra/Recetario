using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class SobrantesDelServicio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PorcionesSobrantes",
                table: "Comandas",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comandas_PorcionesSobrantes",
                table: "Comandas",
                sql: "PorcionesSobrantes IS NULL OR (PorcionesSobrantes >= 0 AND PorcionesSobrantes <= Porciones)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Comandas_PorcionesSobrantes",
                table: "Comandas");

            migrationBuilder.DropColumn(
                name: "PorcionesSobrantes",
                table: "Comandas");
        }
    }
}
