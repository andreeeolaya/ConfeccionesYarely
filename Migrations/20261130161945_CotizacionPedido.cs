using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfeccionesYarely.Migrations
{
    /// <inheritdoc />
    public partial class CotizacionPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CotizacionAceptada",
                table: "Pedidos",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCotizacion",
                table: "Pedidos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRespuestaCotizacion",
                table: "Pedidos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVencimientoCotizacion",
                table: "Pedidos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoRechazoCotizacion",
                table: "Pedidos",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CotizacionAceptada",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "FechaCotizacion",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "FechaRespuestaCotizacion",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "FechaVencimientoCotizacion",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "MotivoRechazoCotizacion",
                table: "Pedidos");
        }
    }
}
