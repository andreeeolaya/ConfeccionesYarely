using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfeccionesYarely.Migrations
{
    /// <inheritdoc />
    public partial class AgregarBitacora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bitacoras",
                columns: table => new
                {
                    IdBitacora = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdUsuario = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Modulo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DireccionIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bitacoras", x => x.IdBitacora);
                    table.CheckConstraint("CK_Bitacora_Accion", "LEN(LTRIM(RTRIM([Accion]))) > 0");
                    table.CheckConstraint("CK_Bitacora_Modulo", "LEN(LTRIM(RTRIM([Modulo]))) > 0");
                    table.ForeignKey(
                        name: "FK_Bitacoras_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bitacoras_FechaRegistro",
                table: "Bitacoras",
                column: "FechaRegistro");

            migrationBuilder.CreateIndex(
                name: "IX_Bitacoras_IdUsuario",
                table: "Bitacoras",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_Bitacoras_Modulo_FechaRegistro",
                table: "Bitacoras",
                columns: new[] { "Modulo", "FechaRegistro" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bitacoras");
        }
    }
}
