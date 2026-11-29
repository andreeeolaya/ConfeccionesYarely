using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Services;

public class InventarioService : IInventarioService
{
    private readonly YarelyDbContext _db;

    public InventarioService(YarelyDbContext db)
    {
        _db = db;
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
            await _db.Database.BeginTransactionAsync();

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
        }

        await _db.SaveChangesAsync();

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
            await _db.Database.BeginTransactionAsync();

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

        await tx.CommitAsync();
    }
}