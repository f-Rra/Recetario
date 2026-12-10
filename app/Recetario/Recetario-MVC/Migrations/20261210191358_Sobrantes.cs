using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class Sobrantes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Sobrantes",
                columns: table => new
                {
                    IdSobrante = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdIngrediente = table.Column<int>(type: "int", nullable: false),
                    IdUnidad = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    Lugar = table.Column<int>(type: "int", nullable: false),
                    IdComanda = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sobrantes", x => x.IdSobrante);
                    table.CheckConstraint("CK_Sobrantes_Cantidad", "Cantidad > 0");
                    table.CheckConstraint("CK_Sobrantes_Lugar", "Lugar IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_Sobrantes_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sobrantes_Comandas_IdComanda",
                        column: x => x.IdComanda,
                        principalTable: "Comandas",
                        principalColumn: "IdComanda",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sobrantes_Ingredientes_IdIngrediente",
                        column: x => x.IdIngrediente,
                        principalTable: "Ingredientes",
                        principalColumn: "IdIngrediente",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sobrantes_Unidades_IdUnidad",
                        column: x => x.IdUnidad,
                        principalTable: "Unidades",
                        principalColumn: "IdUnidad",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_IdComanda",
                table: "Sobrantes",
                column: "IdComanda");

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_IdIngrediente",
                table: "Sobrantes",
                column: "IdIngrediente");

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_IdUnidad",
                table: "Sobrantes",
                column: "IdUnidad");

            migrationBuilder.CreateIndex(
                name: "IX_Sobrantes_UsuarioId",
                table: "Sobrantes",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Sobrantes");
        }
    }
}
