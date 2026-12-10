using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class ControlDeIngresos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CantidadRecibida",
                table: "IngresosDetalle",
                type: "decimal(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControladoPorId",
                table: "Ingresos",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaControl",
                table: "Ingresos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_IngresosDetalle_Recibida",
                table: "IngresosDetalle",
                sql: "CantidadRecibida >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Ingresos_ControladoPorId",
                table: "Ingresos",
                column: "ControladoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Ingresos_AspNetUsers_ControladoPorId",
                table: "Ingresos",
                column: "ControladoPorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ingresos_AspNetUsers_ControladoPorId",
                table: "Ingresos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IngresosDetalle_Recibida",
                table: "IngresosDetalle");

            migrationBuilder.DropIndex(
                name: "IX_Ingresos_ControladoPorId",
                table: "Ingresos");

            migrationBuilder.DropColumn(
                name: "CantidadRecibida",
                table: "IngresosDetalle");

            migrationBuilder.DropColumn(
                name: "ControladoPorId",
                table: "Ingresos");

            migrationBuilder.DropColumn(
                name: "FechaControl",
                table: "Ingresos");
        }
    }
}
