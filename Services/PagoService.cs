using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Services;

public interface IPagoService
{
    Task RegistrarAsync(int pedidoId, decimal monto, string metodo, string tipo, string? observacion, int usuarioId);
    Task AnularAsync(int id, int pedidoId, string motivo, int usuarioId);
}

public class PagoService(YarelyDbContext db) : IPagoService
{
    public static readonly string[] Metodos = ["Efectivo", "Yape / Plin", "Transferencia", "Tarjeta"];

    public static void ValidarImporte(decimal monto, decimal saldo)
    {
        if (monto <= 0 || monto > 99999999 || decimal.Round(monto, 2) != monto)
            throw new InvalidOperationException("Ingrese un importe positivo con un máximo de dos decimales.");
        if (monto > saldo) throw new InvalidOperationException("El importe supera el saldo pendiente del pedido.");
    }

    public async Task RegistrarAsync(int pedidoId, decimal monto, string metodo, string tipo, string? observacion, int usuarioId)
    {
        if (!Metodos.Contains(metodo) || (tipo != "Adelanto" && tipo != "Abono"))
            throw new InvalidOperationException("Seleccione un método y tipo de pago válidos.");
        if (observacion?.Length > 200) throw new InvalidOperationException("La observación admite hasta 200 caracteres.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Bloqueo compartido por pagos y entregas: evita sobrepagos y cierres concurrentes.
        var pedido = await db.Pedidos.FromSqlInterpolated($"SELECT * FROM Pedidos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {pedidoId}").SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("El pedido no existe.");
        if (pedido.Estado is EstadosPedido.Cancelado or EstadosPedido.Entregado)
            throw new InvalidOperationException("No se admiten pagos en pedidos cancelados o cerrados.");
        var pagado = await db.Pagos.Where(p => p.PedidoId == pedidoId && !p.Anulado).SumAsync(p => (decimal?)p.Monto) ?? 0;
        ValidarImporte(monto, pedido.Total - pagado);
        db.Pagos.Add(new Pago { PedidoId = pedidoId, Monto = monto, Metodo = metodo, Tipo = tipo,
            Observacion = observacion?.Trim(), RegistradoPorId = usuarioId });
        pedido.Adelanto = pagado + monto;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task AnularAsync(int id, int pedidoId, string motivo, int usuarioId)
    {
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Length > 200)
            throw new InvalidOperationException("Indique un motivo de anulación de hasta 200 caracteres.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pedido = await db.Pedidos.FromSqlInterpolated($"SELECT * FROM Pedidos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {pedidoId}").SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("El pedido no existe.");
        if (pedido.Estado == EstadosPedido.Entregado)
            throw new InvalidOperationException("No se pueden anular pagos de un pedido cerrado.");
        var pago = await db.Pagos.SingleOrDefaultAsync(p => p.Id == id && p.PedidoId == pedidoId)
            ?? throw new InvalidOperationException("El pago no existe.");
        if (pago.Anulado) throw new InvalidOperationException("El pago ya está anulado.");
        pago.Anulado = true;
        pago.MotivoAnulacion = motivo.Trim();
        pago.FechaAnulacion = DateTime.UtcNow;
        pago.AnuladoPorId = usuarioId;
        pedido.Adelanto = (await db.Pagos.Where(p => p.PedidoId == pedidoId && !p.Anulado && p.Id != id).SumAsync(p => (decimal?)p.Monto)) ?? 0;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
