using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace ConfeccionesYarely.Services;
public interface IEntregaService
{
    Task RegistrarAsync(EntregaViewModel modelo, int usuarioId);
    Task CerrarAsync(int pedidoId);
    Task ConfirmarConformidadAsync(int entregaId, int pedidoId);
}
public class EntregaService(YarelyDbContext db) : IEntregaService
{
    public static void ValidarCantidad(int cantidad, int pendiente)
    {
        if (cantidad <= 0 || cantidad > pendiente)
            throw new InvalidOperationException("La cantidad debe ser positiva y no superar las unidades pendientes.");
    }
    private async Task<Pedido> BloquearAsync(int id) =>
        await db.Pedidos.FromSqlInterpolated($"SELECT * FROM Pedidos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}").SingleOrDefaultAsync()
        ?? throw new InvalidOperationException("El pedido no existe.");
    public async Task RegistrarAsync(EntregaViewModel modelo, int usuarioId)
    {
        if (string.IsNullOrWhiteSpace(modelo.RecibidoPor) || modelo.RecibidoPor.Length > 120 || modelo.Observaciones?.Length > 500)
            throw new InvalidOperationException("Revise el nombre del receptor y las observaciones.");
        if (!modelo.Conformidad && string.IsNullOrWhiteSpace(modelo.Observaciones))
            throw new InvalidOperationException("Indique el motivo de la falta de conformidad.");
        if (modelo.Lineas.Any(l => l.Cantidad < 0) || modelo.Lineas.Select(l => l.DetallePedidoId).Distinct().Count() != modelo.Lineas.Count)
            throw new InvalidOperationException("Hay cantidades negativas o prendas repetidas.");
        var lineas = modelo.Lineas.Where(l => l.Cantidad > 0).ToList();
        if (lineas.Count == 0) throw new InvalidOperationException("Ingrese al menos una cantidad a entregar.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pedido = await BloquearAsync(modelo.PedidoId);
        if (pedido.Estado != EstadosPedido.ListoParaEntrega)
            throw new InvalidOperationException("El pedido debe estar listo para entrega.");
        var detalles = await db.DetallesPedido.Where(d => d.PedidoId == pedido.Id).ToListAsync();
        var entrega = new Entrega { PedidoId = pedido.Id, ResponsableId = usuarioId,
            RecibidoPor = modelo.RecibidoPor.Trim(), Conformidad = modelo.Conformidad, Observaciones = modelo.Observaciones?.Trim() };
        foreach (var linea in lineas)
        {
            var detalle = detalles.SingleOrDefault(d => d.Id == linea.DetallePedidoId)
                ?? throw new InvalidOperationException("Una prenda no pertenece al pedido.");
            var entregado = await db.DetallesEntrega.Where(d => d.DetallePedidoId == detalle.Id).SumAsync(d => (int?)d.Cantidad) ?? 0;
            ValidarCantidad(linea.Cantidad, detalle.Cantidad - entregado);
            entrega.Detalles.Add(new DetalleEntrega { DetallePedidoId = detalle.Id, Cantidad = linea.Cantidad });
        }
        db.Entregas.Add(entrega);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    public async Task ConfirmarConformidadAsync(int entregaId, int pedidoId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pedido = await BloquearAsync(pedidoId);
        if (pedido.Estado != EstadosPedido.ListoParaEntrega) throw new InvalidOperationException("El pedido no admite cambios de conformidad.");
        var entrega = await db.Entregas.SingleOrDefaultAsync(e => e.Id == entregaId && e.PedidoId == pedidoId)
            ?? throw new InvalidOperationException("La entrega no existe.");
        entrega.Conformidad = true;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    public async Task CerrarAsync(int pedidoId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pedido = await BloquearAsync(pedidoId);
        if (pedido.Estado != EstadosPedido.ListoParaEntrega) throw new InvalidOperationException("El pedido no está listo para cerrar.");
        var detalles = await db.DetallesPedido.Where(d => d.PedidoId == pedidoId).ToListAsync();
        if (detalles.Count == 0) throw new InvalidOperationException("El pedido no tiene prendas.");
        foreach (var detalle in detalles)
        {
            var cantidad = await db.DetallesEntrega.Where(d => d.DetallePedidoId == detalle.Id).SumAsync(d => (int?)d.Cantidad) ?? 0;
            if (cantidad != detalle.Cantidad) throw new InvalidOperationException("Faltan prendas por entregar.");
        }
        if (await db.Entregas.AnyAsync(e => e.PedidoId == pedidoId && !e.Conformidad))
            throw new InvalidOperationException("Hay entregas sin conformidad del receptor.");
        var pagado = await db.Pagos.Where(p => p.PedidoId == pedidoId && !p.Anulado).SumAsync(p => (decimal?)p.Monto) ?? 0;
        if (pedido.Total <= 0 || pagado != pedido.Total) throw new InvalidOperationException("El total debe estar pagado exactamente antes del cierre.");
        pedido.Estado = EstadosPedido.Entregado;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
