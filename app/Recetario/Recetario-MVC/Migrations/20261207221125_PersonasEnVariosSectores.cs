using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecetarioMVC.Migrations
{
    /// <inheritdoc />
    public partial class PersonasEnVariosSectores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PersonasSectores",
                columns: table => new
                {
                    IdClasificacion = table.Column<int>(type: "int", nullable: false),
                    IdPersona = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonasSectores", x => new { x.IdClasificacion, x.IdPersona });
                    table.ForeignKey(
                        name: "FK_PersonasSectores_Clasificaciones_IdClasificacion",
                        column: x => x.IdClasificacion,
                        principalTable: "Clasificaciones",
                        principalColumn: "IdClasificacion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PersonasSectores_Personas_IdPersona",
                        column: x => x.IdPersona,
                        principalTable: "Personas",
                        principalColumn: "IdPersona",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonasSectores_IdPersona",
                table: "PersonasSectores",
                column: "IdPersona");

            // El sector que cada persona ya tenía pasa a la tabla nueva, antes de borrar la columna
            migrationBuilder.Sql(
                "INSERT INTO PersonasSectores (IdPersona, IdClasificacion) " +
                "SELECT IdPersona, IdClasificacion FROM Personas WHERE IdClasificacion IS NOT NULL");

            migrationBuilder.DropForeignKey(
                name: "FK_Personas_Clasificaciones_IdClasificacion",
                table: "Personas");

            migrationBuilder.DropIndex(
                name: "IX_Personas_IdClasificacion",
                table: "Personas");

            migrationBuilder.DropColumn(
                name: "IdClasificacion",
                table: "Personas");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdClasificacion",
                table: "Personas",
                type: "int",
                nullable: true);

            // Si cubría varios sectores, al volver atrás se queda con uno solo: el de menor id
            migrationBuilder.Sql(
                "UPDATE p SET p.IdClasificacion = " +
                "(SELECT MIN(ps.IdClasificacion) FROM PersonasSectores ps WHERE ps.IdPersona = p.IdPersona) " +
                "FROM Personas p");

            migrationBuilder.CreateIndex(
                name: "IX_Personas_IdClasificacion",
                table: "Personas",
                column: "IdClasificacion");

            migrationBuilder.AddForeignKey(
                name: "FK_Personas_Clasificaciones_IdClasificacion",
                table: "Personas",
                column: "IdClasificacion",
                principalTable: "Clasificaciones",
                principalColumn: "IdClasificacion",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropTable(
                name: "PersonasSectores");
        }
    }
}
