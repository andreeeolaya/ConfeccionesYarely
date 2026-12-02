using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfeccionesYarely.Migrations
{
    /// <inheritdoc />
    public partial class AmpliarPagosYAgregarEntregas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NumeroReferencia",
                table: "Pagos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RegistradoPorId",
                table: "Pagos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoPago",
                table: "Pagos",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Anticipo");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_DetallesPedido_Id_PedidoId",
                table: "DetallesPedido",
                columns: new[] { "Id", "PedidoId" });

            migrationBuilder.CreateTable(
                name: "Entregas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    DetallePedidoId = table.Column<int>(type: "int", nullable: false),
                    FechaEntrega = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CantidadEntregada = table.Column<int>(type: "int", nullable: false),
                    ResponsableId = table.Column<int>(type: "int", nullable: false),
                    RecibidoPor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ConformidadCliente = table.Column<bool>(type: "bit", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entregas", x => x.Id);
                    table.CheckConstraint("CK_Entrega_Cantidad", "[CantidadEntregada] > 0");
                    table.CheckConstraint("CK_Entrega_RecibidoPor", "LEN(LTRIM(RTRIM([RecibidoPor]))) > 0");
                    table.ForeignKey(
                        name: "FK_Entregas_DetallesPedido_DetallePedidoId_PedidoId",
                        columns: x => new { x.DetallePedidoId, x.PedidoId },
                        principalTable: "DetallesPedido",
                        principalColumns: new[] { "Id", "PedidoId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Entregas_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Entregas_Usuarios_ResponsableId",
                        column: x => x.ResponsableId,
                        principalTable: "Usuarios",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_RegistradoPorId",
                table: "Pagos",
                column: "RegistradoPorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Pago_Monto",
                table: "Pagos",
                sql: "[Monto] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Pago_TipoPago",
                table: "Pagos",
                sql: "[TipoPago] IN ('Anticipo','Abono','Pago final')");

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_DetallePedidoId_PedidoId",
                table: "Entregas",
                columns: new[] { "DetallePedidoId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_PedidoId",
                table: "Entregas",
                column: "PedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_ResponsableId",
                table: "Entregas",
                column: "ResponsableId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Usuarios_RegistradoPorId",
                table: "Pagos",
                column: "RegistradoPorId",
                principalTable: "Usuarios",
                principalColumn: "IdUsuario",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Usuarios_RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropTable(
                name: "Entregas");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Pago_Monto",
                table: "Pagos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Pago_TipoPago",
                table: "Pagos");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_DetallesPedido_Id_PedidoId",
                table: "DetallesPedido");

            migrationBuilder.DropColumn(
                name: "NumeroReferencia",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "TipoPago",
                table: "Pagos");
        }
    }
}
