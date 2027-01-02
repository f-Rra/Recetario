using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class SumarRubrosYSubrubros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Rubros",
                columns: table => new
                {
                    IdRubro = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rubros", x => x.IdRubro);
                });

            migrationBuilder.CreateTable(
                name: "Subrubros",
                columns: table => new
                {
                    IdSubrubro = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRubro = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subrubros", x => x.IdSubrubro);
                    table.ForeignKey(
                        name: "FK_Subrubros_Rubros_IdRubro",
                        column: x => x.IdRubro,
                        principalTable: "Rubros",
                        principalColumn: "IdRubro",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rubros_Nombre",
                table: "Rubros",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subrubros_IdRubro_Nombre",
                table: "Subrubros",
                columns: new[] { "IdRubro", "Nombre" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Subrubros");

            migrationBuilder.DropTable(
                name: "Rubros");
        }
    }
}
