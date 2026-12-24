using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class ComandaDelDia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "IdRecetaNueva",
                table: "MenuCambios",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "Agregada",
                table: "Comandas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Borrador",
                table: "Comandas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Cambiada",
                table: "Comandas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Quitada",
                table: "Comandas",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Agregada",
                table: "Comandas");

            migrationBuilder.DropColumn(
                name: "Borrador",
                table: "Comandas");

            migrationBuilder.DropColumn(
                name: "Cambiada",
                table: "Comandas");

            migrationBuilder.DropColumn(
                name: "Quitada",
                table: "Comandas");

            migrationBuilder.AlterColumn<int>(
                name: "IdRecetaNueva",
                table: "MenuCambios",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
