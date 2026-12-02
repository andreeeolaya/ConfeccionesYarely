using System.Data;
using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Services
{
    public class PagoService : IPagoService
    {
        private readonly YarelyDbContext _context;
        private readonly ICotizacionService _cotizacionService;
        private readonly IAuditoriaService _auditoriaService;

        private static readonly HashSet<string> TiposPagoPermitidos = new()
        {
            "Anticipo",
            "Abono",
            "Pago final"
        };

        private static readonly HashSet<string> MetodosPagoPermitidos = new()
        {
            "Efectivo",
            "Yape / Plin",
            "Transferencia",
            "Tarjeta"
        };

        private static readonly HashSet<string> EstadosBloqueadosEliminacion = new()
        {
            EstadosPedido.Confirmado,
            EstadosPedido.EnProduccion,
            EstadosPedido.ControlCalidad,
            EstadosPedido.ListoParaEntrega,
            EstadosPedido.Entregado,
            EstadosPedido.Cancelado
        };

        public PagoService(
            YarelyDbContext context,
            ICotizacionService cotizacionService,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _cotizacionService = cotizacionService;
            _auditoriaService = auditoriaService;
        }

        public async Task<(bool Exito, string Mensaje)> RegistrarPagoAsync(
            int pedidoId,
            decimal monto,
            string tipoPago,
            string metodo,
            int registradoPorId,
            string? numeroReferencia = null,
            string? observacion = null)
        {
            if (pedidoId <= 0)
            {
                return (false, "El identificador del pedido no es válido.");
            }

            if (monto <= 0m || monto > 99999999m)
            {
                return (false, "El monto del pago no es válido.");
            }

            if (monto != Math.Round(
                monto, 2, MidpointRounding.AwayFromZero))
            {
                return (false,
                    "El monto no puede tener más de dos decimales.");
            }

            tipoPago = tipoPago?.Trim() ?? string.Empty;
            metodo = metodo?.Trim() ?? string.Empty;

            if (!TiposPagoPermitidos.Contains(tipoPago))
            {
                return (false, "El tipo de pago no es válido.");
            }

            if (!MetodosPagoPermitidos.Contains(metodo))
            {
                return (false, "El método de pago no es válido.");
            }

            numeroReferencia = string.IsNullOrWhiteSpace(numeroReferencia)
                ? null
                : numeroReferencia.Trim();

            observacion = string.IsNullOrWhiteSpace(observacion)
                ? null
                : observacion.Trim();

            if (numeroReferencia?.Length > 100)
            {
                return (false,
                    "La referencia no puede superar los 100 caracteres.");
            }

            if (observacion?.Length > 200)
            {
                return (false,
                    "La observación no puede superar los 200 caracteres.");
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                return (false, "El pedido no existe.");
            }

            if (pedido.Estado == EstadosPedido.Cancelado ||
                pedido.Estado == EstadosPedido.Entregado)
            {
                return (false,
                    "El estado del pedido no permite registrar pagos.");
            }

            var usuarioValido = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == registradoPorId &&
                    u.Estado);

            if (!usuarioValido)
            {
                return (false,
                    "El usuario responsable no existe o está inactivo.");
            }

            var pagosExistentes = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedidoId)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(
                pedido, pagosExistentes);

            if (pedido.Detalles.Count == 0 || pedido.Total <= 0m)
            {
                return (false,
                    "El pedido debe tener prendas y un total mayor a cero.");
            }

            var totalPagado = pagosExistentes.Sum(p => p.Monto);

            if (totalPagado > pedido.Total)
            {
                return (false,
                    "El pedido presenta inconsistencias en los importes registrados.");
            }

            var saldoPendiente =
                _cotizacionService.CalcularSaldoPendiente(
                    pedido.Total, pagosExistentes);

            if (saldoPendiente <= 0m)
            {
                return (false, "El pedido no tiene saldo pendiente.");
            }

            if (monto > saldoPendiente)
            {
                return (false,
                    $"El monto no puede superar el saldo pendiente ({saldoPendiente:0.00}).");
            }

            if (tipoPago == "Pago final" &&
                monto != saldoPendiente)
            {
                return (false,
                    "El pago final debe cubrir todo el saldo pendiente.");
            }

            var pago = new Pago
            {
                PedidoId = pedidoId,
                Monto = monto,
                FechaPago = DateTime.UtcNow,
                TipoPago = tipoPago,
                Metodo = metodo,
                NumeroReferencia = numeroReferencia,
                RegistradoPorId = registradoPorId,
                Observacion = observacion
            };

            _context.Pagos.Add(pago);

            var todosLosPagos = pagosExistentes
                .Append(pago)
                .ToList();

            _cotizacionService.RecalcularTotalesPedido(
                pedido, todosLosPagos);

            var nuevoSaldo =
                _cotizacionService.CalcularSaldoPendiente(
                    pedido.Total, todosLosPagos);

            await _context.SaveChangesAsync();

            // AUDITORÍA DEL REGISTRO DE PAGO

            await _auditoriaService.RegistrarAsync(
                "RegistrarPago",
                "Pagos",
                $"Pedido ID: {pedidoId}. " +
                $"Pago ID: {pago.Id}. " +
                $"Tipo: {pago.TipoPago}. " +
                $"Método: {pago.Metodo}. " +
                $"Monto: S/ {pago.Monto:0.00}. " +
                $"Saldo anterior: S/ {saldoPendiente:0.00}. " +
                $"Saldo nuevo: S/ {nuevoSaldo:0.00}.",
                registradoPorId);

            await transaccion.CommitAsync();

            return (true, "Pago registrado correctamente.");
        }

        public async Task<List<Pago>> ObtenerPagosPorPedidoAsync(
            int pedidoId)
        {
            return await _context.Pagos
                .AsNoTracking()
                .Include(p => p.RegistradoPor)
                .Where(p => p.PedidoId == pedidoId)
                .OrderByDescending(p => p.FechaPago)
                .ThenByDescending(p => p.Id)
                .ToListAsync();
        }

        public async Task<decimal> CalcularSaldoPendienteAsync(
            int pedidoId)
        {
            var pedido = await _context.Pedidos
                .AsNoTracking()
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                throw new InvalidOperationException(
                    "El pedido no existe.");
            }

            var pagos = await ObtenerPagosPorPedidoAsync(pedidoId);

            _cotizacionService.RecalcularTotalesPedido(
                pedido, pagos);

            return _cotizacionService.CalcularSaldoPendiente(
                pedido.Total, pagos);
        }

        public async Task<(bool Exito, string Mensaje)> EliminarPagoAsync(
            int id,
            int pedidoId,
            int usuarioId)
        {
            if (id <= 0 || pedidoId <= 0 || usuarioId <= 0)
            {
                return (false,
                    "Los identificadores proporcionados no son válidos.");
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var usuarioValido = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == usuarioId &&
                    u.Estado);

            if (!usuarioValido)
            {
                return (false,
                    "El usuario responsable no existe o está inactivo.");
            }

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                return (false, "El pedido no existe.");
            }

            if (EstadosBloqueadosEliminacion.Contains(pedido.Estado))
            {
                return (false,
                    "No se pueden eliminar pagos en el estado actual del pedido.");
            }

            if (await _context.OrdenesProduccion
                .AnyAsync(o => o.PedidoId == pedidoId))
            {
                return (false,
                    "El pedido ya tiene una orden de producción.");
            }

            var pago = await _context.Pagos
                .FirstOrDefaultAsync(p =>
                    p.Id == id && p.PedidoId == pedidoId);

            if (pago == null)
            {
                return (false, "El pago no existe.");
            }

            var pagosRestantes = await _context.Pagos
                .AsNoTracking()
                .Where(p =>
                    p.PedidoId == pedidoId && p.Id != id)
                .ToListAsync();

            var pagosAnteriores = pagosRestantes
                .Append(pago)
                .ToList();

            _cotizacionService.RecalcularTotalesPedido(
                pedido, pagosAnteriores);

            var saldoAnterior =
                _cotizacionService.CalcularSaldoPendiente(
                    pedido.Total, pagosAnteriores);

            var pagoId = pago.Id;
            var montoEliminado = pago.Monto;
            var tipoPago = pago.TipoPago;
            var metodoPago = pago.Metodo;
            var registradoPorOriginal = pago.RegistradoPorId;

            _context.Pagos.Remove(pago);

            _cotizacionService.RecalcularTotalesPedido(
                pedido, pagosRestantes);

            var nuevoSaldo =
                _cotizacionService.CalcularSaldoPendiente(
                    pedido.Total, pagosRestantes);

            await _context.SaveChangesAsync();

            // AUDITORÍA DE LA ELIMINACIÓN DE PAGO

            await _auditoriaService.RegistrarAsync(
                "EliminarPago",
                "Pagos",
                $"Pedido ID: {pedidoId}. " +
                $"Pago eliminado ID: {pagoId}. " +
                $"Tipo: {tipoPago}. " +
                $"Método: {metodoPago}. " +
                $"Monto eliminado: S/ {montoEliminado:0.00}. " +
                $"Registrado originalmente por usuario ID: " +
                $"{registradoPorOriginal?.ToString() ?? "Sin registro"}. " +
                $"Saldo anterior: S/ {saldoAnterior:0.00}. " +
                $"Saldo nuevo: S/ {nuevoSaldo:0.00}.",
                usuarioId);

            await transaccion.CommitAsync();

            return (true, "Pago eliminado correctamente.");
        }
    }
}