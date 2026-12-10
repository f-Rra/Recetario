using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class CierreDeSobrantes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CerradoPorId",
                table: "Sobrantes",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Cierre",
                table: "Sobrantes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCierre",
                table: "Sobrantes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_CerradoPorId",
                table: "Sobrantes",
                column: "CerradoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_FechaCierre",
                table: "Sobrantes",
                column: "FechaCierre");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sobrantes_Cierre",
                table: "Sobrantes",
                sql: "Cierre IN (1, 2)");

            migrationBuilder.AddForeignKey(
                name: "FK_Sobrantes_AspNetUsers_CerradoPorId",
                table: "Sobrantes",
                column: "CerradoPorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sobrantes_AspNetUsers_CerradoPorId",
                table: "Sobrantes");

            migrationBuilder.DropIndex(
                name: "IX_Sobrantes_CerradoPorId",
                table: "Sobrantes");

            migrationBuilder.DropIndex(
                name: "IX_Sobrantes_FechaCierre",
                table: "Sobrantes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Sobrantes_Cierre",
                table: "Sobrantes");

            migrationBuilder.DropColumn(
                name: "CerradoPorId",
                table: "Sobrantes");

            migrationBuilder.DropColumn(
                name: "Cierre",
                table: "Sobrantes");

            migrationBuilder.DropColumn(
                name: "FechaCierre",
                table: "Sobrantes");
        }
    }
}
