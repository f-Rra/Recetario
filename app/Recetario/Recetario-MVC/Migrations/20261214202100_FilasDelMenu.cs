using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class FilasDelMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MenuItems_Fila",
                table: "MenuItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MenuCambios_Fila",
                table: "MenuCambios");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenuItems_Fila",
                table: "MenuItems",
                sql: "Fila IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenuCambios_Fila",
                table: "MenuCambios",
                sql: "Fila IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MenuItems_Fila",
                table: "MenuItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MenuCambios_Fila",
                table: "MenuCambios");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenuItems_Fila",
                table: "MenuItems",
                sql: "Fila IN (1, 2, 3, 4, 5, 6)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MenuCambios_Fila",
                table: "MenuCambios",
                sql: "Fila IN (1, 2, 3, 4, 5, 6)");
        }
    }
}
