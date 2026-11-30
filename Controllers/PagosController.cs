using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador,RecepcionVentas")]
    public class PagosController : Controller
    {
        private readonly YarelyDbContext _context;
        private readonly ICotizacionService _cotizacionService;

        public PagosController(YarelyDbContext context, ICotizacionService cotizacionService)
        {
            _context = context;
            _cotizacionService = cotizacionService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarAnticipo(int pedidoId, decimal monto, string metodo = "Efectivo", string? observacion = null)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                return NotFound();
            }

            if (monto <= 0)
            {
                TempData["ErrorPago"] = "El monto del anticipo debe ser mayor a 0.00.";
                return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
            }

            _cotizacionService.RecalcularTotalesPedido(pedido);

            var pagosExistentes = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedidoId)
                .ToListAsync();

            var saldoActual = _cotizacionService.CalcularSaldoPendiente(pedido.Total, pagosExistentes);

            if (pedido.Total > 0 && monto > saldoActual)
            {
                TempData["ErrorPago"] = $"El anticipo ({monto:0.00}) no puede superar el saldo pendiente ({saldoActual:0.00}).";
                return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
            }

            var pago = new Pago
            {
                PedidoId = pedidoId,
                Monto = Math.Round(monto, 2, MidpointRounding.AwayFromZero),
                FechaPago = DateTime.UtcNow,
                Metodo = string.IsNullOrWhiteSpace(metodo) ? "Efectivo" : metodo.Trim(),
                Observacion = string.IsNullOrWhiteSpace(observacion) ? "Anticipo de pedido" : observacion.Trim()
            };

            _context.Pagos.Add(pago);

            var todosLosPagos = pagosExistentes.Append(pago).ToList();
            _cotizacionService.RecalcularTotalesPedido(pedido, todosLosPagos);

            await _context.SaveChangesAsync();

            return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarPago(int id, int pedidoId)
        {
            var pago = await _context.Pagos.FirstOrDefaultAsync(p => p.Id == id && p.PedidoId == pedidoId);
            if (pago != null)
            {
                _context.Pagos.Remove(pago);
                await _context.SaveChangesAsync();

                var pedido = await _context.Pedidos
                    .Include(p => p.Detalles)
                    .FirstOrDefaultAsync(p => p.Id == pedidoId);

                if (pedido != null)
                {
                    var pagosRestantes = await _context.Pagos
                        .AsNoTracking()
                        .Where(p => p.PedidoId == pedidoId)
                        .ToListAsync();

                    _cotizacionService.RecalcularTotalesPedido(pedido, pagosRestantes);
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
        }
    }
}
