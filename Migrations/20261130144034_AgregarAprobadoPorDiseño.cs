using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfeccionesYarely.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAprobadoPorDiseño : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AprobadoPorId",
                table: "Diseños",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Diseños_AprobadoPorId",
                table: "Diseños",
                column: "AprobadoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Diseños_Usuarios_AprobadoPorId",
                table: "Diseños",
                column: "AprobadoPorId",
                principalTable: "Usuarios",
                principalColumn: "IdUsuario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Diseños_Usuarios_AprobadoPorId",
                table: "Diseños");

            migrationBuilder.DropIndex(
                name: "IX_Diseños_AprobadoPorId",
                table: "Diseños");

            migrationBuilder.DropColumn(
                name: "AprobadoPorId",
                table: "Diseños");
        }
    }
}
