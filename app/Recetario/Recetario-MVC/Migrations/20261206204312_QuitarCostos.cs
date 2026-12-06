using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class QuitarCostos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CostosDetalle");

            migrationBuilder.DropTable(
                name: "Costos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Costos",
                columns: table => new
                {
                    IdCosto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReceta = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CostoTotal = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Porciones = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Costos", x => x.IdCosto);
                    table.CheckConstraint("CK_Costos_Porciones", "Porciones > 0");
                    table.ForeignKey(
                        name: "FK_Costos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Costos_Recetas_IdReceta",
                        column: x => x.IdReceta,
                        principalTable: "Recetas",
                        principalColumn: "IdReceta",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CostosDetalle",
                columns: table => new
                {
                    IdCostoDetalle = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCosto = table.Column<int>(type: "int", nullable: false),
                    IdIngrediente = table.Column<int>(type: "int", nullable: false),
                    CantBruta = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostosDetalle", x => x.IdCostoDetalle);
                    table.ForeignKey(
                        name: "FK_CostosDetalle_Costos_IdCosto",
                        column: x => x.IdCosto,
                        principalTable: "Costos",
                        principalColumn: "IdCosto",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CostosDetalle_Ingredientes_IdIngrediente",
                        column: x => x.IdIngrediente,
                        principalTable: "Ingredientes",
                        principalColumn: "IdIngrediente",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Costos_IdReceta",
                table: "Costos",
                column: "IdReceta");

            migrationBuilder.CreateIndex(
                name: "IX_Costos_UsuarioId",
                table: "Costos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CostosDetalle_IdCosto",
                table: "CostosDetalle",
                column: "IdCosto");

            migrationBuilder.CreateIndex(
                name: "IX_CostosDetalle_IdIngrediente",
                table: "CostosDetalle",
                column: "IdIngrediente");
        }
    }
}
