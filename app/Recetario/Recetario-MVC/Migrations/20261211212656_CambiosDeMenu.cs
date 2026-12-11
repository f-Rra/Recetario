using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class CambiosDeMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MenuCambios",
                columns: table => new
                {
                    IdMenuCambio = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Fila = table.Column<int>(type: "int", nullable: false),
                    IdRecetaAnterior = table.Column<int>(type: "int", nullable: false),
                    IdRecetaNueva = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Registrado = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuCambios", x => x.IdMenuCambio);
                    table.CheckConstraint("CK_MenuCambios_Fila", "Fila IN (1, 2, 3, 4, 5, 6)");
                    table.ForeignKey(
                        name: "FK_MenuCambios_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuCambios_Recetas_IdRecetaAnterior",
                        column: x => x.IdRecetaAnterior,
                        principalTable: "Recetas",
                        principalColumn: "IdReceta",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuCambios_Recetas_IdRecetaNueva",
                        column: x => x.IdRecetaNueva,
                        principalTable: "Recetas",
                        principalColumn: "IdReceta",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MenuCambios_Fecha",
                table: "MenuCambios",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCambios_IdRecetaAnterior",
                table: "MenuCambios",
                column: "IdRecetaAnterior");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCambios_IdRecetaNueva",
                table: "MenuCambios",
                column: "IdRecetaNueva");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCambios_UsuarioId",
                table: "MenuCambios",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MenuCambios");
        }
    }
}
