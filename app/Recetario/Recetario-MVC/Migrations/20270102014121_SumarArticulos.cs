using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class SumarArticulos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Articulos",
                columns: table => new
                {
                    IdArticulo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdIngrediente = table.Column<int>(type: "int", nullable: false),
                    IdSubrubro = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Envase = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SueltasPorEnvase = table.Column<int>(type: "int", nullable: true),
                    Contenido = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Articulos", x => x.IdArticulo);
                    table.CheckConstraint("CK_Articulos_Contenido", "Contenido IS NULL OR Contenido > 0");
                    table.CheckConstraint("CK_Articulos_SueltasPorEnvase", "SueltasPorEnvase IS NULL OR SueltasPorEnvase > 0");
                    table.ForeignKey(
                        name: "FK_Articulos_Ingredientes_IdIngrediente",
                        column: x => x.IdIngrediente,
                        principalTable: "Ingredientes",
                        principalColumn: "IdIngrediente",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Articulos_Subrubros_IdSubrubro",
                        column: x => x.IdSubrubro,
                        principalTable: "Subrubros",
                        principalColumn: "IdSubrubro",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_IdIngrediente",
                table: "Articulos",
                column: "IdIngrediente");

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_IdSubrubro",
                table: "Articulos",
                column: "IdSubrubro");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Articulos");
        }
    }
}
