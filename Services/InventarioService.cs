using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Services;

public class InventarioService : IInventarioService
{
    private readonly YarelyDbContext _db;
    private readonly IAuditoriaService _auditoriaService;

    public InventarioService(
        YarelyDbContext db,
        IAuditoriaService auditoriaService)
    {
        _db = db;
        _auditoriaService = auditoriaService;
    }

    public async Task RegistrarCompraAsync(
        int proveedorId,
        IReadOnlyCollection<LineaCompraInput> lineas,
        string? observaciones)
    {
        if (lineas.Count == 0)
        {
            throw new InvalidOperationException(
                "Agrega al menos un detalle a la compra.");
        }

        if (lineas.Any(l =>
            l.Cantidad <= 0 ||
            l.PrecioUnitario <= 0))
        {
            throw new InvalidOperationException(
                "Cantidad y precio deben ser mayores a cero.");
        }

        await using var tx =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var proveedor = await _db.Proveedores
            .FirstOrDefaultAsync(p =>
                p.Id == proveedorId &&
                p.Activo);

        if (proveedor == null)
        {
            throw new InvalidOperationException(
                "Proveedor no válido o inactivo.");
        }

        var compra = new Compra
        {
            ProveedorId = proveedorId,
            Observaciones = observaciones,
            Estado = "Registrada",
            FechaCompra = DateTime.Now
        };

        foreach (var linea in lineas)
        {
            var material = await _db.Materiales
                .FirstOrDefaultAsync(m =>
                    m.Id == linea.MaterialId &&
                    m.Activo);

            if (material == null)
            {
                throw new InvalidOperationException(
                    "Material no válido.");
            }

            decimal subtotal = Math.Round(
                linea.Cantidad * linea.PrecioUnitario,
                2);

            compra.Detalles.Add(new DetalleCompra
            {
                MaterialId = material.Id,
                Cantidad = linea.Cantidad,
                PrecioUnitario = linea.PrecioUnitario,
                Subtotal = subtotal
            });
        }

        compra.Total = compra.Detalles.Sum(d => d.Subtotal);

        _db.Compras.Add(compra);

        await _db.SaveChangesAsync();

        foreach (var detalle in compra.Detalles)
        {
            var material = await _db.Materiales
                .FirstAsync(m => m.Id == detalle.MaterialId);

            decimal stockAnterior = material.StockActual;

            material.StockActual += detalle.Cantidad;

            var movimiento = new MovimientoInventario
            {
                MaterialId = material.Id,
                Tipo = "Entrada",
                Cantidad = detalle.Cantidad,
                StockAnterior = stockAnterior,
                StockNuevo = material.StockActual,
                CompraId = compra.Id,
                Motivo = $"Compra #{compra.Id}"
            };

            _db.MovimientosInventario.Add(movimiento);

            await _db.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "RegistrarEntradaPorCompra",
                "Inventario",
                $"Compra ID: {compra.Id}. " +
                $"Movimiento ID: {movimiento.Id}. " +
                $"Material ID: {material.Id}. " +
                $"Código: {material.Codigo}. " +
                $"Cantidad: {detalle.Cantidad}. " +
                $"Stock anterior: {stockAnterior}. " +
                $"Stock nuevo: {material.StockActual}.");
        }

        await _auditoriaService.RegistrarAsync(
            "RegistrarCompra",
            "Compras",
            $"Compra ID: {compra.Id}. " +
            $"Proveedor ID: {proveedorId}. " +
            $"Detalles: {compra.Detalles.Count}. " +
            $"Total: S/ {compra.Total:F2}. " +
            $"Estado: {compra.Estado}.");

        await tx.CommitAsync();
    }

    public async Task AjustarStockAsync(
        int materialId,
        decimal cantidad,
        string tipo,
        string motivo)
    {
        if (cantidad <= 0)
        {
            throw new InvalidOperationException(
                "La cantidad debe ser positiva.");
        }

        if (tipo != "Entrada" &&
            tipo != "Salida" &&
            tipo != "Ajuste")
        {
            throw new InvalidOperationException(
                "Tipo de movimiento no válido.");
        }

        await using var tx =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var material = await _db.Materiales
            .FirstOrDefaultAsync(m =>
                m.Id == materialId &&
                m.Activo);

        if (material == null)
        {
            throw new InvalidOperationException(
                "Material no encontrado.");
        }

        decimal anterior = material.StockActual;
        decimal nuevoStock;

        if (tipo == "Salida")
        {
            nuevoStock = anterior - cantidad;
        }
        else if (tipo == "Entrada")
        {
            nuevoStock = anterior + cantidad;
        }
        else
        {
            nuevoStock = cantidad;
        }

        if (nuevoStock < 0)
        {
            throw new InvalidOperationException(
                "Stock insuficiente para registrar la salida.");
        }

        material.StockActual = nuevoStock;

        var movimiento = new MovimientoInventario
        {
            MaterialId = materialId,
            Tipo = tipo,
            Cantidad = cantidad,
            StockAnterior = anterior,
            StockNuevo = nuevoStock,
            Motivo = motivo
        };

        _db.MovimientosInventario.Add(movimiento);

        await _db.SaveChangesAsync();

        string accion = tipo switch
        {
            "Entrada" => "RegistrarEntradaInventario",
            "Salida" => "RegistrarSalidaInventario",
            "Ajuste" => "RegistrarAjusteInventario",
            _ => "RegistrarMovimientoInventario"
        };

        await _auditoriaService.RegistrarAsync(
            accion,
            "Inventario",
            $"Movimiento ID: {movimiento.Id}. " +
            $"Material ID: {material.Id}. " +
            $"Código: {material.Codigo}. " +
            $"Tipo: {tipo}. " +
            $"Cantidad: {cantidad}. " +
            $"Stock anterior: {anterior}. " +
            $"Stock nuevo: {nuevoStock}.");

        await tx.CommitAsync();
    }

    public async Task RegistrarConsumoAsync(
        int ordenId,
        int materialId,
        decimal cantidad,
        string? observaciones)
    {
        if (cantidad <= 0)
        {
            throw new InvalidOperationException(
                "La cantidad debe ser mayor a cero.");
        }

        await using var tx =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var orden = await _db.OrdenesProduccion
            .FirstOrDefaultAsync(o =>
                o.Id == ordenId &&
                o.Estado != "Cancelada");

        if (orden == null)
        {
            throw new InvalidOperationException(
                "Orden no válida.");
        }

        var material = await _db.Materiales
            .FirstOrDefaultAsync(m =>
                m.Id == materialId &&
                m.Activo);

        if (material == null)
        {
            throw new InvalidOperationException(
                "Material no válido.");
        }

        if (material.StockActual < cantidad)
        {
            throw new InvalidOperationException(
                $"Stock insuficiente. Disponible: " +
                $"{material.StockActual} {material.UnidadMedida}.");
        }

        decimal stockAnterior = material.StockActual;

        material.StockActual -= cantidad;

        var consumo = new ConsumoMaterial
        {
            OrdenProduccionId = ordenId,
            MaterialId = materialId,
            Cantidad = cantidad,
            CostoUnitario = material.CostoUnitario,
            Observaciones = observaciones,
            Fecha = DateTime.Now
        };

        _db.ConsumosMaterial.Add(consumo);

        var movimiento = new MovimientoInventario
        {
            MaterialId = materialId,
            Tipo = "Salida",
            Cantidad = cantidad,
            StockAnterior = stockAnterior,
            StockNuevo = material.StockActual,
            OrdenProduccionId = ordenId,
            Motivo = $"Consumo orden #{ordenId}"
        };

        _db.MovimientosInventario.Add(movimiento);

        await _db.SaveChangesAsync();

        await _auditoriaService.RegistrarAsync(
            "RegistrarConsumoMaterial",
            "Inventario",
            $"Consumo ID: {consumo.Id}. " +
            $"Movimiento ID: {movimiento.Id}. " +
            $"Orden ID: {ordenId}. " +
            $"Material ID: {materialId}. " +
            $"Código: {material.Codigo}. " +
            $"Cantidad: {cantidad}. " +
            $"Costo unitario: S/ {consumo.CostoUnitario:F2}. " +
            $"Stock anterior: {stockAnterior}. " +
            $"Stock nuevo: {material.StockActual}.");

        await tx.CommitAsync();
    }
}