using System.Data;
using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Services
{
    public class EntregaService : IEntregaService
    {
        private readonly YarelyDbContext _context;
        private readonly IAuditoriaService _auditoriaService;

        public EntregaService(
            YarelyDbContext context,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _auditoriaService = auditoriaService;
        }

        public async Task<(bool Exito, string Mensaje)> RegistrarEntregaAsync(
            int pedidoId,
            int detallePedidoId,
            int cantidadEntregada,
            int responsableId,
            string recibidoPor,
            bool conformidadCliente,
            string? observaciones = null)
        {
            if (pedidoId <= 0 || detallePedidoId <= 0)
            {
                return (false, "Los datos del pedido no son válidos.");
            }

            if (cantidadEntregada <= 0)
            {
                return (false, "La cantidad entregada debe ser mayor a cero.");
            }

            recibidoPor = recibidoPor?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(recibidoPor))
            {
                return (false, "Debe ingresar el nombre de la persona que recibe el pedido.");
            }

            if (recibidoPor.Length > 120)
            {
                return (false, "El nombre del receptor no puede superar los 120 caracteres.");
            }

            observaciones = string.IsNullOrWhiteSpace(observaciones)
                ? null
                : observaciones.Trim();

            if (observaciones?.Length > 500)
            {
                return (false, "Las observaciones no pueden superar los 500 caracteres.");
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

            if (pedido.Estado != EstadosPedido.ListoParaEntrega)
            {
                return (false, "El pedido debe estar en estado 'Listo para entrega'.");
            }

            var detalle = pedido.Detalles
                .FirstOrDefault(d => d.Id == detallePedidoId);

            if (detalle == null)
            {
                return (false, "El detalle seleccionado no pertenece al pedido.");
            }

            var responsableValido = await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario == responsableId &&
                    u.Estado);

            if (!responsableValido)
            {
                return (false, "El usuario responsable no existe o está inactivo.");
            }

            var totalEntregado = await _context.Entregas
                .Where(e =>
                    e.PedidoId == pedidoId &&
                    e.DetallePedidoId == detallePedidoId)
                .SumAsync(e => (int?)e.CantidadEntregada) ?? 0;

            var cantidadPendiente = detalle.Cantidad - totalEntregado;

            if (cantidadPendiente <= 0)
            {
                return (false, "Todas las prendas de este detalle ya fueron entregadas.");
            }

            if (cantidadEntregada > cantidadPendiente)
            {
                return (false,
                    $"La cantidad entregada no puede superar las {cantidadPendiente} prendas pendientes.");
            }

            var entrega = new Entrega
            {
                PedidoId = pedidoId,
                DetallePedidoId = detallePedidoId,
                FechaEntrega = DateTime.UtcNow,
                CantidadEntregada = cantidadEntregada,
                ResponsableId = responsableId,
                RecibidoPor = recibidoPor,
                ConformidadCliente = conformidadCliente,
                Observaciones = observaciones
            };

            _context.Entregas.Add(entrega);

            await _context.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "RegistrarEntrega",
                "Entregas",
                $"Pedido ID: {pedidoId}. " +
                $"Entrega ID: {entrega.Id}. " +
                $"Detalle ID: {detallePedidoId}. " +
                $"Cantidad entregada: {cantidadEntregada}. " +
                $"Pendientes anteriores: {cantidadPendiente}. " +
                $"Pendientes actuales: {cantidadPendiente - cantidadEntregada}. " +
                $"Conformidad: {(conformidadCliente ? "Sí" : "No")}. " +
                $"Responsable ID: {responsableId}.",
                responsableId);

            await transaccion.CommitAsync();

            return (true, "Entrega registrada correctamente.");
        }

        public async Task<List<Entrega>> ObtenerEntregasPorPedidoAsync(
            int pedidoId)
        {
            return await _context.Entregas
                .AsNoTracking()
                .Include(e => e.Responsable)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Prenda)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Talla)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Color)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Diseño)
                .Where(e => e.PedidoId == pedidoId)
                .OrderByDescending(e => e.FechaEntrega)
                .ThenByDescending(e => e.Id)
                .ToListAsync();
        }

        public async Task<int> CalcularCantidadEntregadaAsync(
            int detallePedidoId)
        {
            return await _context.Entregas
                .AsNoTracking()
                .Where(e => e.DetallePedidoId == detallePedidoId)
                .SumAsync(e => (int?)e.CantidadEntregada) ?? 0;
        }

        public async Task<int> CalcularCantidadPendienteAsync(
            int detallePedidoId)
        {
            var detalle = await _context.DetallesPedido
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == detallePedidoId);

            if (detalle == null)
            {
                throw new InvalidOperationException(
                    "El detalle del pedido no existe.");
            }

            var cantidadEntregada =
                await CalcularCantidadEntregadaAsync(detallePedidoId);

            return Math.Max(0, detalle.Cantidad - cantidadEntregada);
        }

        public async Task<bool> PedidoCompletamenteEntregadoAsync(
            int pedidoId)
        {
            var detalles = await _context.DetallesPedido
                .AsNoTracking()
                .Where(d => d.PedidoId == pedidoId)
                .ToListAsync();

            if (detalles.Count == 0)
            {
                return false;
            }

            var entregas = await _context.Entregas
                .AsNoTracking()
                .Where(e => e.PedidoId == pedidoId)
                .GroupBy(e => e.DetallePedidoId)
                .Select(g => new
                {
                    DetallePedidoId = g.Key,
                    CantidadEntregada = g.Sum(e => e.CantidadEntregada)
                })
                .ToListAsync();

            var cantidadesEntregadas = entregas.ToDictionary(
                e => e.DetallePedidoId,
                e => e.CantidadEntregada);

            foreach (var detalle in detalles)
            {
                if (!cantidadesEntregadas.TryGetValue(
                        detalle.Id, out var cantidadEntregada) ||
                    cantidadEntregada != detalle.Cantidad)
                {
                    return false;
                }
            }

            return true;
        }

        public async Task<(bool Exito, string Mensaje)> ConfirmarConformidadAsync(
            int entregaId,
            int pedidoId,
            int usuarioId)
        {
            if (entregaId <= 0 || pedidoId <= 0 || usuarioId <= 0)
            {
                return (false, "Los datos proporcionados no son válidos.");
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
                return (false, "El usuario no existe o está inactivo.");
            }

            var entrega = await _context.Entregas
                .Include(e => e.Pedido)
                .FirstOrDefaultAsync(e =>
                    e.Id == entregaId &&
                    e.PedidoId == pedidoId);

            if (entrega == null)
            {
                return (false, "La entrega no existe.");
            }

            if (entrega.Pedido == null ||
                entrega.Pedido.Estado != EstadosPedido.ListoParaEntrega)
            {
                return (false,
                    "El estado actual del pedido no permite confirmar la conformidad.");
            }

            if (entrega.ConformidadCliente)
            {
                return (false, "La entrega ya cuenta con conformidad.");
            }

            entrega.ConformidadCliente = true;

            await _context.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "ConfirmarConformidad",
                "Entregas",
                $"Pedido ID: {pedidoId}. " +
                $"Entrega ID: {entrega.Id}. " +
                $"Detalle ID: {entrega.DetallePedidoId}. " +
                $"Cantidad entregada: {entrega.CantidadEntregada}. " +
                $"Conformidad anterior: No. Conformidad nueva: Sí. " +
                $"Responsable original ID: {entrega.ResponsableId}. " +
                $"Usuario que confirma ID: {usuarioId}.",
                usuarioId);

            await transaccion.CommitAsync();

            return (true, "Conformidad confirmada correctamente.");
        }

        public async Task<bool> TodasLasEntregasConformesAsync(
            int pedidoId)
        {
            var entregas = await _context.Entregas
                .AsNoTracking()
                .Where(e => e.PedidoId == pedidoId)
                .Select(e => e.ConformidadCliente)
                .ToListAsync();

            return entregas.Count > 0 &&
                   entregas.All(conforme => conforme);
        }
    }
}
