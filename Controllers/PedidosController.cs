using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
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
        private readonly ICotizacionService _cotizacionService;

        private static readonly string[] EstadosValidos = EstadosPedido.Todos;

        private static readonly HashSet<string> EstadosBloqueadosEdicion = new()
        {
            EstadosPedido.Confirmado,
            EstadosPedido.EnProduccion,
            EstadosPedido.ControlCalidad,
            EstadosPedido.ListoParaEntrega,
            EstadosPedido.Entregado,
            EstadosPedido.Cancelado
        };

        private static readonly Dictionary<string, HashSet<string>> TransicionesPermitidas = new()
        {
            [EstadosPedido.Recibido] = new() { EstadosPedido.Cotizado, EstadosPedido.Confirmado, EstadosPedido.Cancelado },
            [EstadosPedido.Cotizado] = new() { EstadosPedido.Confirmado, EstadosPedido.EnProduccion, EstadosPedido.Cancelado },
            [EstadosPedido.Confirmado] = new() { EstadosPedido.EnProduccion, EstadosPedido.Cancelado },
            [EstadosPedido.EnProduccion] = new() { EstadosPedido.ControlCalidad, EstadosPedido.ListoParaEntrega, EstadosPedido.Cancelado },
            [EstadosPedido.ControlCalidad] = new() { EstadosPedido.ListoParaEntrega, EstadosPedido.EnProduccion },
            [EstadosPedido.ListoParaEntrega] = new() { EstadosPedido.Entregado },
            [EstadosPedido.Entregado] = new(),
            [EstadosPedido.Cancelado] = new()
        };

        public PedidosController(YarelyDbContext context, ICotizacionService cotizacionService)
        {
            _context = context;
            _cotizacionService = cotizacionService;
        }

        private static bool EsTransicionValida(string? estadoActual, string nuevoEstado)
        {
            if (string.IsNullOrWhiteSpace(estadoActual) || estadoActual == nuevoEstado)
            {
                return true;
            }

            return TransicionesPermitidas.TryGetValue(estadoActual, out var destinos) && destinos.Contains(nuevoEstado);
        }

        private async Task<string?> ValidarConfirmacionPedidoAsync(Pedido pedido)
        {
            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedido.Id)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(pedido, pagos);

            if (pedido.Detalles.Count == 0 || pedido.Total <= 0)
            {
                return "No se puede confirmar un pedido sin prendas o con total igual a cero.";
            }

            if (!pedido.FechaCotizacion.HasValue || pedido.CotizacionAceptada != true)
            {
                return "No se puede confirmar el pedido: la cotización debe estar emitida y aceptada.";
            }

            if (pedido.FechaVencimientoCotizacion.HasValue && pedido.FechaVencimientoCotizacion.Value.Date < DateTime.Today)
            {
                return "No se puede confirmar el pedido: la cotización aceptada está vencida.";
            }

            var totalPagado = pagos.Where(p => !p.Anulado).Sum(p => p.Monto);
            if (totalPagado <= 0 && pedido.Adelanto <= 0)
            {
                return "No se puede confirmar el pedido: debe registrar al menos un anticipo antes de confirmar.";
            }

            return null;
        }

        private async Task CargarCombosPedidoAsync(int? clienteId = null, string? estado = null)
        {
            var clientes = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Activo || c.Id == clienteId)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            ViewBag.Clientes = new SelectList(clientes, "Id", "Nombre", clienteId);
            ViewBag.Estados = new SelectList(EstadosValidos, estado ?? EstadosPedido.Recibido);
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

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedidoId)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(pedido, pagos);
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

            var pagosPedido = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedido.Id)
                .OrderByDescending(p => p.FechaPago)
                .ToListAsync();

            await CargarCombosDetalleAsync();
            ViewBag.Estados = new SelectList(EstadosValidos, pedido.Estado);
            ViewBag.Pagos = pagosPedido;
            ViewBag.SaldoPendiente = _cotizacionService.CalcularSaldoPendiente(pedido.Total, pagosPedido);
            return View(pedido);
        }

        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> Create()
        {
            await CargarCombosPedidoAsync(estado: EstadosPedido.Recibido);
            var modelo = new Pedido
            {
                FechaEntrega = DateTime.Today.AddDays(7),
                Estado = EstadosPedido.Recibido,
                Adelanto = 0,
                Total = 0
            };
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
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
            pedido.Estado = EstadosPedido.Recibido;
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

        [Authorize(Roles = "Administrador,RecepcionVentas")]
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

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado) || await _context.Pagos.AnyAsync(p => p.PedidoId == pedido.Id && !p.Anulado))
            {
                TempData["ErrorEstado"] = $"No se puede editar un pedido cuando está en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id = pedido.Id });
            }

            await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);
            return View(pedido);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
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

            if (EstadosBloqueadosEdicion.Contains(existente.Estado) || await _context.Pagos.AnyAsync(p => p.PedidoId == existente.Id && !p.Anulado))
            {
                TempData["ErrorEstado"] = $"No se puede editar un pedido cuando está en estado '{existente.Estado}'.";
                return RedirectToAction(nameof(Details), new { id = existente.Id });
            }

            var totalActual = existente.Detalles.Sum(d => _cotizacionService.CalcularSubtotalDetalle(d));

            if (pedido.Adelanto < 0)
            {
                ModelState.AddModelError(nameof(pedido.Adelanto), "El adelanto no puede ser negativo.");
            }
            else if (totalActual > 0 && pedido.Adelanto > totalActual)
            {
                ModelState.AddModelError(nameof(pedido.Adelanto), "El adelanto no puede exceder el total del pedido.");
            }

            if (!EstadosValidos.Contains(pedido.Estado) || pedido.Estado == EstadosPedido.Entregado || !EsTransicionValida(existente.Estado, pedido.Estado))
            {
                ModelState.AddModelError(nameof(pedido.Estado), "Estado de pedido no válido.");
            }

            if (pedido.Estado == EstadosPedido.Confirmado && existente.Estado != EstadosPedido.Confirmado)
            {
                var errorConfirmacion = await ValidarConfirmacionPedidoAsync(existente);
                if (errorConfirmacion != null)
                {
                    ModelState.AddModelError(nameof(pedido.Estado), errorConfirmacion);
                }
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
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> Cotizar(int id, int diasVigencia = 7)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado) || await _context.Pagos.AnyAsync(p => p.PedidoId == pedido.Id && !p.Anulado))
            {
                TempData["ErrorEstado"] = $"No se puede volver a cotizar un pedido en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == id)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(pedido, pagos);

            if (pedido.Detalles.Count == 0 || pedido.Total <= 0)
            {
                TempData["ErrorEstado"] = "Agregue al menos un ítem con monto mayor a cero antes de generar la cotización.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!EsTransicionValida(pedido.Estado, EstadosPedido.Cotizado))
            {
                TempData["ErrorEstado"] = $"No se puede cotizar un pedido en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.Estado = EstadosPedido.Cotizado;
            pedido.FechaCotizacion = DateTime.UtcNow;
            pedido.FechaVencimientoCotizacion = DateTime.Today.AddDays(diasVigencia > 0 ? diasVigencia : 7);
            pedido.CotizacionAceptada = null;
            pedido.FechaRespuestaCotizacion = null;
            pedido.MotivoRechazoCotizacion = null;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> AceptarCotizacion(int id)
        {
            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }

            if (pedido.Estado != EstadosPedido.Cotizado || !pedido.FechaCotizacion.HasValue)
            {
                TempData["ErrorEstado"] = "Solo se puede aceptar una cotización vigente en estado 'Cotizado'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (pedido.FechaVencimientoCotizacion.HasValue && pedido.FechaVencimientoCotizacion.Value.Date < DateTime.Today)
            {
                TempData["ErrorEstado"] = "La cotización está vencida. Genere una nueva cotización.";
                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.CotizacionAceptada = true;
            pedido.FechaRespuestaCotizacion = DateTime.UtcNow;
            pedido.MotivoRechazoCotizacion = null;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> RechazarCotizacion(int id, string? motivo)
        {
            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }

            if (pedido.Estado != EstadosPedido.Cotizado || !pedido.FechaCotizacion.HasValue)
            {
                TempData["ErrorEstado"] = "Solo se puede rechazar una cotización en estado 'Cotizado'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.CotizacionAceptada = false;
            pedido.FechaRespuestaCotizacion = DateTime.UtcNow;
            pedido.MotivoRechazoCotizacion = string.IsNullOrWhiteSpace(motivo) ? "Rechazada por el cliente" : motivo.Trim();
            pedido.Estado = EstadosPedido.Cancelado;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> ConfirmarPedido(int id)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (!EsTransicionValida(pedido.Estado, EstadosPedido.Confirmado))
            {
                TempData["ErrorEstado"] = $"No se puede confirmar un pedido en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var error = await ValidarConfirmacionPedidoAsync(pedido);
            if (error != null)
            {
                TempData["ErrorEstado"] = error;
                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.Estado = EstadosPedido.Confirmado;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> AgregarDetalle(DetallePedido detalle)
        {
            var pedido = await _context.Pedidos.FindAsync(detalle.PedidoId);
            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado) || await _context.Pagos.AnyAsync(p => p.PedidoId == pedido.Id && !p.Anulado))
            {
                TempData["ErrorDetalle"] = $"No se pueden agregar ítems cuando el pedido está en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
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

            detalle.Subtotal = _cotizacionService.CalcularSubtotalDetalle(detalle);
            _context.DetallesPedido.Add(detalle);
            await _context.SaveChangesAsync();

            await RecalcularTotalPedidoAsync(detalle.PedidoId);
            return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> EliminarDetalle(int id, int pedidoId)
        {
            var pedido = await _context.Pedidos.FindAsync(pedidoId);
            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado) || await _context.Pagos.AnyAsync(p => p.PedidoId == pedido.Id && !p.Anulado))
            {
                TempData["ErrorDetalle"] = $"No se pueden quitar ítems cuando el pedido está en estado '{pedido.Estado}'.";
                return RedirectToAction(nameof(Details), new { id = pedidoId });
            }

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
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (!EstadosValidos.Contains(nuevoEstado) || nuevoEstado == EstadosPedido.Entregado)
            {
                TempData["ErrorEstado"] = "Para cerrar el pedido utilice Gestión de entregas; se comprobarán cantidades, conformidad y saldo.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!EsTransicionValida(pedido.Estado, nuevoEstado))
            {
                TempData["ErrorEstado"] = $"No se puede cambiar de '{pedido.Estado}' a '{nuevoEstado}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (nuevoEstado == EstadosPedido.Confirmado ||
                (pedido.Estado == EstadosPedido.Cotizado && nuevoEstado == EstadosPedido.EnProduccion))
            {
                var error = await ValidarConfirmacionPedidoAsync(pedido);
                if (error != null)
                {
                    TempData["ErrorEstado"] = error;
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            pedido.Estado = nuevoEstado;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Administrador,RecepcionVentas")]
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
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido != null)
            {
                if (await _context.Pagos.AnyAsync(p => p.PedidoId == id) || await _context.Entregas.AnyAsync(e => e.PedidoId == id) || await _context.OrdenesProduccion.AnyAsync(o => o.PedidoId == id))
                {
                    TempData["ErrorEstado"] = "No se puede eliminar un pedido con pagos, entregas o producción registrados.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                _context.DetallesPedido.RemoveRange(pedido.Detalles);
                _context.Pedidos.Remove(pedido);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}


