using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class PedidosController : Controller
    {
        private readonly YarelyDbContext _context;

        private static readonly string[] EstadosValidos =
        {
            "Recibido",
            "Cotizado",
            "Confirmado",
            "En producción",
            "Control de calidad",
            "Listo para entrega",
            "Entregado",
            "Cancelado"
        };

        private static readonly Dictionary<string, HashSet<string>> TransicionesPermitidas = new()
        {
            ["Recibido"] = new() { "Cotizado", "Confirmado", "Cancelado" },
            ["Cotizado"] = new() { "Confirmado", "En producción", "Cancelado" },
            ["Confirmado"] = new() { "En producción", "Cancelado" },
            ["En producción"] = new() { "Control de calidad", "Listo para entrega", "Cancelado" },
            ["Control de calidad"] = new() { "Listo para entrega", "En producción" },
            ["Listo para entrega"] = new() { "Entregado" },
            ["Entregado"] = new(),
            ["Cancelado"] = new()
        };

        public PedidosController(YarelyDbContext context)
        {
            _context = context;
        }

        private static bool EsTransicionValida(string? estadoActual, string nuevoEstado)
        {
            if (string.IsNullOrWhiteSpace(estadoActual) || estadoActual == nuevoEstado)
            {
                return true;
            }

            return TransicionesPermitidas.TryGetValue(estadoActual, out var destinos) && destinos.Contains(nuevoEstado);
        }

        private async Task CargarCombosPedidoAsync(int? clienteId = null, string? estado = null)
        {
            var clientes = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Activo || c.Id == clienteId)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            ViewBag.Clientes = new SelectList(clientes, "Id", "Nombre", clienteId);
            ViewBag.Estados = new SelectList(EstadosValidos, estado ?? "Recibido");
        }

        private async Task CargarCombosDetalleAsync(
            int? prendaId = null,
            int? tallaId = null,
            int? colorId = null,
            int? diseñoId = null)
        {
            var prendas = await _context.Prendas
                .AsNoTracking()
                .Where(p => p.Activo || p.Id == prendaId)
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            var tallas = await _context.Tallas
                .AsNoTracking()
                .Where(t => t.Activo || t.Id == tallaId)
                .OrderBy(t => t.Codigo)
                .ToListAsync();

            var colores = await _context.Colores
                .AsNoTracking()
                .Where(c => c.Activo || c.Id == colorId)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            var diseños = await _context.Diseños
                .AsNoTracking()
                .Where(d => d.Activo || d.Id == diseñoId)
                .OrderByDescending(d => d.Id)
                .ToListAsync();

            ViewBag.Prendas = new SelectList(prendas, "Id", "Nombre", prendaId);
            ViewBag.Tallas = new SelectList(tallas, "Id", "Codigo", tallaId);
            ViewBag.Colores = new SelectList(colores, "Id", "Nombre", colorId);
            ViewBag.Diseños = new SelectList(diseños, "Id", "Nombre", diseñoId);
        }

        private async Task RecalcularTotalPedidoAsync(int pedidoId)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                return;
            }

            foreach (var det in pedido.Detalles)
            {
                det.Subtotal = Math.Round(det.Cantidad * det.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
            }

            pedido.Total = pedido.Detalles.Sum(d => d.Subtotal);

            if (pedido.Adelanto > pedido.Total)
            {
                pedido.Adelanto = pedido.Total;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<IActionResult> Index(string? buscar, string? estado)
        {
            var query = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Detalles)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(p =>
                    (p.Cliente != null && p.Cliente.Nombre.Contains(filtro)) ||
                    p.Estado.Contains(filtro) ||
                    (p.Observaciones != null && p.Observaciones.Contains(filtro)));
            }

            if (!string.IsNullOrWhiteSpace(estado) && EstadosValidos.Contains(estado))
            {
                query = query.Where(p => p.Estado == estado);
            }

            ViewBag.Buscar = buscar;
            ViewBag.EstadoFiltro = estado;
            ViewBag.EstadosFiltro = new SelectList(EstadosValidos, estado);

            var lista = await query.OrderByDescending(p => p.Id).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Prenda)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Talla)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Color)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Diseño)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            await CargarCombosDetalleAsync();
            ViewBag.Estados = new SelectList(EstadosValidos, pedido.Estado);
            return View(pedido);
        }

        public async Task<IActionResult> Create()
        {
            await CargarCombosPedidoAsync(estado: "Recibido");
            var modelo = new Pedido
            {
                FechaEntrega = DateTime.Today.AddDays(7),
                Estado = "Recibido",
                Adelanto = 0,
                Total = 0
            };
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Pedido pedido)
        {
            if (pedido.FechaEntrega.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(pedido.FechaEntrega), "La fecha de entrega no puede ser anterior a hoy.");
            }

            if (pedido.Adelanto < 0)
            {
                ModelState.AddModelError(nameof(pedido.Adelanto), "El adelanto no puede ser negativo.");
            }

            if (!ModelState.IsValid)
            {
                await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);
                return View(pedido);
            }

            pedido.FechaRegistro = DateTime.UtcNow;
            pedido.Estado = EstadosValidos.Contains(pedido.Estado) ? pedido.Estado : "Recibido";
            pedido.Total = 0;
            if (pedido.Adelanto < 0)
            {
                pedido.Adelanto = 0;
            }
            pedido.Observaciones = string.IsNullOrWhiteSpace(pedido.Observaciones) ? null : pedido.Observaciones.Trim();

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = pedido.Id });
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }

            await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);
            return View(pedido);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Pedido pedido)
        {
            if (id != pedido.Id)
            {
                return NotFound();
            }

            var existente = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (existente == null)
            {
                return NotFound();
            }

            var totalActual = existente.Detalles.Sum(d => Math.Round(d.Cantidad * d.PrecioUnitario, 2, MidpointRounding.AwayFromZero));

            if (pedido.Adelanto < 0)
            {
                ModelState.AddModelError(nameof(pedido.Adelanto), "El adelanto no puede ser negativo.");
            }
            else if (totalActual > 0 && pedido.Adelanto > totalActual)
            {
                ModelState.AddModelError(nameof(pedido.Adelanto), "El adelanto no puede exceder el total del pedido.");
            }

            if (!EstadosValidos.Contains(pedido.Estado))
            {
                ModelState.AddModelError(nameof(pedido.Estado), "Estado de pedido no válido.");
            }

            if (!ModelState.IsValid)
            {
                await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);
                return View(pedido);
            }

            existente.ClienteId = pedido.ClienteId;
            existente.FechaEntrega = pedido.FechaEntrega;
            existente.Estado = pedido.Estado;
            existente.Adelanto = pedido.Adelanto;
            existente.Observaciones = string.IsNullOrWhiteSpace(pedido.Observaciones) ? null : pedido.Observaciones.Trim();

            await _context.SaveChangesAsync();
            await RecalcularTotalPedidoAsync(existente.Id);

            return RedirectToAction(nameof(Details), new { id = existente.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarDetalle(DetallePedido detalle)
        {
            var pedido = await _context.Pedidos.FindAsync(detalle.PedidoId);
            if (pedido == null)
            {
                return NotFound();
            }

            if (detalle.Cantidad <= 0)
            {
                TempData["ErrorDetalle"] = "La cantidad debe ser mayor que cero.";
                return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
            }

            if (detalle.PrecioUnitario <= 0)
            {
                var prenda = await _context.Prendas.AsNoTracking().FirstOrDefaultAsync(p => p.Id == detalle.PrendaId);
                detalle.PrecioUnitario = prenda?.PrecioBase ?? 0;
            }

            if (detalle.PrecioUnitario <= 0)
            {
                TempData["ErrorDetalle"] = "El precio unitario debe ser mayor que cero.";
                return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
            }

            detalle.Subtotal = Math.Round(detalle.Cantidad * detalle.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
            _context.DetallesPedido.Add(detalle);
            await _context.SaveChangesAsync();

            await RecalcularTotalPedidoAsync(detalle.PedidoId);
            return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarDetalle(int id, int pedidoId)
        {
            var detalle = await _context.DetallesPedido.FirstOrDefaultAsync(d => d.Id == id && d.PedidoId == pedidoId);
            if (detalle != null)
            {
                _context.DetallesPedido.Remove(detalle);
                await _context.SaveChangesAsync();
                await RecalcularTotalPedidoAsync(pedidoId);
            }

            return RedirectToAction(nameof(Details), new { id = pedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }

            if (!EstadosValidos.Contains(nuevoEstado))
            {
                TempData["ErrorEstado"] = "El estado seleccionado no es válido.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!EsTransicionValida(pedido.Estado, nuevoEstado))
            {
                TempData["ErrorEstado"] = $"No se puede cambiar de '{pedido.Estado}' a '{nuevoEstado}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.Estado = nuevoEstado;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Detalles)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            return View(pedido);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido != null)
            {
                _context.DetallesPedido.RemoveRange(pedido.Detalles);
                _context.Pedidos.Remove(pedido);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
