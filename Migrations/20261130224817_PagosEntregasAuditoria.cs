using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfeccionesYarely.Migrations
{
    /// <inheritdoc />
    public partial class PagosEntregasAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Pedidos_PedidoId",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_PedidoId",
                table: "Pagos");

            migrationBuilder.AddColumn<bool>(
                name: "Anulado",
                table: "Pagos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "AnuladoPorId",
                table: "Pagos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAnulacion",
                table: "Pagos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "Pagos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RegistradoPorId",
                table: "Pagos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "Pagos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Adelanto");

            migrationBuilder.AddColumn<string>(
                name: "CamposModificados",
                table: "Bitacoras",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Entidad",
                table: "Bitacoras",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistroId",
                table: "Bitacoras",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioNombre",
                table: "Bitacoras",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Entregas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    FechaEntrega = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResponsableId = table.Column<int>(type: "int", nullable: false),
                    RecibidoPor = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Conformidad = table.Column<bool>(type: "bit", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entregas", x => x.Id);
                    table.CheckConstraint("CK_Entrega_Receptor", "LEN(LTRIM(RTRIM([RecibidoPor]))) > 0");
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

            migrationBuilder.CreateTable(
                name: "DetallesEntrega",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntregaId = table.Column<int>(type: "int", nullable: false),
                    DetallePedidoId = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetallesEntrega", x => x.Id);
                    table.CheckConstraint("CK_DetalleEntrega_Cantidad", "[Cantidad] > 0");
                    table.ForeignKey(
                        name: "FK_DetallesEntrega_DetallesPedido_DetallePedidoId",
                        column: x => x.DetallePedidoId,
                        principalTable: "DetallesPedido",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DetallesEntrega_Entregas_EntregaId",
                        column: x => x.EntregaId,
                        principalTable: "Entregas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_AnuladoPorId",
                table: "Pagos",
                column: "AnuladoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_PedidoId_Anulado",
                table: "Pagos",
                columns: new[] { "PedidoId", "Anulado" });

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_RegistradoPorId",
                table: "Pagos",
                column: "RegistradoPorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Pago_Monto",
                table: "Pagos",
                sql: "[Monto] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Pago_Tipo",
                table: "Pagos",
                sql: "[Tipo] IN ('Adelanto','Abono')");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesEntrega_DetallePedidoId",
                table: "DetallesEntrega",
                column: "DetallePedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesEntrega_EntregaId_DetallePedidoId",
                table: "DetallesEntrega",
                columns: new[] { "EntregaId", "DetallePedidoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_PedidoId_FechaEntrega",
                table: "Entregas",
                columns: new[] { "PedidoId", "FechaEntrega" });

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_ResponsableId",
                table: "Entregas",
                column: "ResponsableId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Pedidos_PedidoId",
                table: "Pagos",
                column: "PedidoId",
                principalTable: "Pedidos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Usuarios_AnuladoPorId",
                table: "Pagos",
                column: "AnuladoPorId",
                principalTable: "Usuarios",
                principalColumn: "IdUsuario",
                onDelete: ReferentialAction.Restrict);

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
                name: "FK_Pagos_Pedidos_PedidoId",
                table: "Pagos");

            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Usuarios_AnuladoPorId",
                table: "Pagos");

            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Usuarios_RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropTable(
                name: "DetallesEntrega");

            migrationBuilder.DropTable(
                name: "Entregas");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_AnuladoPorId",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_PedidoId_Anulado",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Pago_Monto",
                table: "Pagos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Pago_Tipo",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "Anulado",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "AnuladoPorId",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "FechaAnulacion",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "RegistradoPorId",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "CamposModificados",
                table: "Bitacoras");

            migrationBuilder.DropColumn(
                name: "Entidad",
                table: "Bitacoras");

            migrationBuilder.DropColumn(
                name: "RegistroId",
                table: "Bitacoras");

            migrationBuilder.DropColumn(
                name: "UsuarioNombre",
                table: "Bitacoras");

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_PedidoId",
                table: "Pagos",
                column: "PedidoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Pedidos_PedidoId",
                table: "Pagos",
                column: "PedidoId",
                principalTable: "Pedidos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

