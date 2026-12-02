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
    [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
    public class PedidosController : Controller
    {
        private readonly YarelyDbContext _context;
        private readonly ICotizacionService _cotizacionService;
        private readonly IAuditoriaService _auditoriaService;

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

        public PedidosController(
            YarelyDbContext context,
            ICotizacionService cotizacionService,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _cotizacionService = cotizacionService;
            _auditoriaService = auditoriaService;
        }

        private static bool EsTransicionValida(string? estadoActual, string nuevoEstado)
        {
            if (string.IsNullOrWhiteSpace(estadoActual) || estadoActual == nuevoEstado)
            {
                return true;
            }

            return TransicionesPermitidas.TryGetValue(estadoActual, out var destinos)
                && destinos.Contains(nuevoEstado);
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

            if (pedido.FechaVencimientoCotizacion.HasValue &&
                pedido.FechaVencimientoCotizacion.Value.Date < DateTime.Today)
            {
                return "No se puede confirmar el pedido: la cotización aceptada está vencida.";
            }

            var totalPagado = pagos.Sum(p => p.Monto);

            if (totalPagado <= 0)
            {
                return "No se puede confirmar el pedido: debe registrar al menos un anticipo antes de confirmar.";
            }

            return null;
        }

        private async Task<string?> ValidarCierrePedidoAsync(Pedido pedido)
        {
            if (pedido.Estado != EstadosPedido.ListoParaEntrega)
            {
                return "El pedido debe estar en estado 'Listo para entrega' antes de cerrarlo.";
            }

            if (pedido.Detalles.Count == 0 ||
                pedido.Detalles.Any(d => d.Cantidad <= 0 || d.PrecioUnitario <= 0m))
            {
                return "No se puede cerrar un pedido sin prendas válidas.";
            }

            var entregas = await _context.Entregas
                .AsNoTracking()
                .Where(e => e.PedidoId == pedido.Id)
                .ToListAsync();

            var cantidadesEntregadas = entregas
                .GroupBy(e => e.DetallePedidoId)
                .ToDictionary(g => g.Key, g => g.Sum(e => (long)e.CantidadEntregada));

            if (entregas.Count == 0 || pedido.Detalles.Any(d =>
                !cantidadesEntregadas.TryGetValue(d.Id, out var cantidad) ||
                cantidad != d.Cantidad))
            {
                return "No se puede cerrar el pedido: las cantidades entregadas deben coincidir con todas las prendas solicitadas.";
            }

            if (entregas.Any(e => !e.ConformidadCliente))
            {
                return "No se puede cerrar el pedido: existen entregas sin conformidad del cliente.";
            }

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedido.Id)
                .ToListAsync();

            var totalCalculado = pedido.Detalles.Sum(d =>
                _cotizacionService.CalcularSubtotalDetalle(d));
            var totalPagado = pagos.Sum(p => p.Monto);

            if (totalCalculado <= 0m || pagos.Any(p => p.Monto <= 0m) ||
                pedido.Total != totalCalculado || pedido.Adelanto != totalPagado ||
                totalPagado > totalCalculado)
            {
                return "No se puede cerrar el pedido: existen inconsistencias en los importes. Revise los datos antes de continuar.";
            }

            if (totalPagado < totalCalculado)
            {
                return $"No se puede cerrar el pedido: existe un saldo pendiente de S/ {totalCalculado - totalPagado:0.00}.";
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

            var lista = await query
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var pedidosIds = lista.Select(p => p.Id).ToList();

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => pedidosIds.Contains(p.PedidoId))
                .ToListAsync();

            var pagosPorPedido = pagos.ToLookup(p => p.PedidoId);

            foreach (var pedido in lista)
            {
                _cotizacionService.RecalcularTotalesPedido(
                    pedido,
                    pagosPorPedido[pedido.Id]);
            }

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
                .Include(p => p.RegistradoPor)
                .Where(p => p.PedidoId == pedido.Id)
                .OrderByDescending(p => p.FechaPago)
                .ThenByDescending(p => p.Id)
                .ToListAsync();

            var entregasPedido = await _context.Entregas
                .AsNoTracking()
                .Include(e => e.Responsable)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Prenda)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Talla)
                .Include(e => e.DetallePedido)
                    .ThenInclude(d => d!.Color)
                .Where(e => e.PedidoId == pedido.Id)
                .OrderByDescending(e => e.FechaEntrega)
                .ThenByDescending(e => e.Id)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(pedido, pagosPedido);

            await CargarCombosDetalleAsync();

            ViewBag.Estados = new SelectList(EstadosValidos, pedido.Estado);

            ViewBag.Pagos = pagosPedido;

            ViewBag.SaldoPendiente = _cotizacionService.CalcularSaldoPendiente(
                pedido.Total,
                pagosPedido);

            ViewBag.Entregas = entregasPedido;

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
                Adelanto = 0m,
                Total = 0m
            };

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> Create(
            [Bind("ClienteId,FechaEntrega,Observaciones")] Pedido pedido)
        {
            pedido.Total = 0m;
            pedido.Adelanto = 0m;
            pedido.Estado = EstadosPedido.Recibido;

            ModelState.Remove(nameof(Pedido.Total));
            ModelState.Remove(nameof(Pedido.Adelanto));
            ModelState.Remove(nameof(Pedido.Estado));

            if (pedido.FechaEntrega.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(pedido.FechaEntrega),
                    "La fecha de entrega no puede ser anterior a hoy.");
            }

            if (!ModelState.IsValid)
            {
                await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);
                return View(pedido);
            }

            pedido.FechaRegistro = DateTime.UtcNow;

            pedido.Observaciones = string.IsNullOrWhiteSpace(pedido.Observaciones)
                ? null
                : pedido.Observaciones.Trim();

            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            _context.Pedidos.Add(pedido);

            await _context.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "CrearPedido",
                "Pedidos",
                $"Pedido ID: {pedido.Id}. Cliente ID: {pedido.ClienteId}. Estado: {pedido.Estado}. Entrega programada: {pedido.FechaEntrega:yyyy-MM-dd}.");

            await transaccion.CommitAsync();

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

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado))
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
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,ClienteId,FechaEntrega,Estado,Observaciones")] Pedido pedido)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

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

            if (EstadosBloqueadosEdicion.Contains(existente.Estado))
            {
                TempData["ErrorEstado"] = $"No se puede editar un pedido cuando está en estado '{existente.Estado}'.";

                return RedirectToAction(nameof(Details), new { id = existente.Id });
            }

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == id)
                .ToListAsync();

            _cotizacionService.RecalcularTotalesPedido(existente, pagos);

            pedido.Total = existente.Total;
            pedido.Adelanto = existente.Adelanto;

            ModelState.Remove(nameof(Pedido.Total));
            ModelState.Remove(nameof(Pedido.Adelanto));

            if (!EstadosValidos.Contains(pedido.Estado))
            {
                ModelState.AddModelError(
                    nameof(pedido.Estado),
                    "Estado de pedido no válido.");
            }
            else if (!EsTransicionValida(existente.Estado, pedido.Estado))
            {
                ModelState.AddModelError(
                    nameof(pedido.Estado),
                    "La transición de estado no está permitida.");
            }

            if (pedido.Estado == EstadosPedido.Confirmado ||
                (existente.Estado == EstadosPedido.Cotizado &&
                 pedido.Estado == EstadosPedido.EnProduccion))
            {
                var errorConfirmacion = await ValidarConfirmacionPedidoAsync(existente);

                if (errorConfirmacion != null)
                {
                    ModelState.AddModelError(
                        nameof(pedido.Estado),
                        errorConfirmacion);
                }
            }

            if (!ModelState.IsValid)
            {
                await CargarCombosPedidoAsync(pedido.ClienteId, pedido.Estado);

                return View(pedido);
            }

            var estadoAnterior = existente.Estado;
            var camposModificados = new List<string>();
            if (existente.ClienteId != pedido.ClienteId) camposModificados.Add("ClienteId");
            if (existente.FechaEntrega != pedido.FechaEntrega) camposModificados.Add("FechaEntrega");
            if (existente.Observaciones != (string.IsNullOrWhiteSpace(pedido.Observaciones) ? null : pedido.Observaciones.Trim())) camposModificados.Add("Observaciones");

            existente.ClienteId = pedido.ClienteId;
            existente.FechaEntrega = pedido.FechaEntrega;
            existente.Estado = pedido.Estado;

            existente.Observaciones = string.IsNullOrWhiteSpace(pedido.Observaciones)
                ? null
                : pedido.Observaciones.Trim();

            await _context.SaveChangesAsync();

            if (camposModificados.Count > 0)
            {
                await _auditoriaService.RegistrarAsync(
                    "ActualizarPedido", "Pedidos",
                    $"Pedido ID: {existente.Id}. Campos modificados: {string.Join(", ", camposModificados)}.");
            }

            if (estadoAnterior != existente.Estado)
            {
                await _auditoriaService.RegistrarAsync(
                    existente.Estado == EstadosPedido.Confirmado ? "ConfirmarPedido" : "CambiarEstadoPedido",
                    "Pedidos",
                    $"Pedido ID: {existente.Id}. Estado anterior: {estadoAnterior}. Estado nuevo: {existente.Estado}.");
            }

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id = existente.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> Cotizar(int id, int diasVigencia = 7)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado))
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
            await _auditoriaService.RegistrarAsync(
                "GenerarCotizacion",
                "Cotizaciones",
                $"Pedido ID: {pedido.Id}. Total: S/ {pedido.Total:0.00}. Vencimiento: {pedido.FechaVencimientoCotizacion:yyyy-MM-dd}. Estado: {pedido.Estado}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> AceptarCotizacion(int id)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos.FindAsync(id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (pedido.Estado != EstadosPedido.Cotizado ||
                !pedido.FechaCotizacion.HasValue)
            {
                TempData["ErrorEstado"] = "Solo se puede aceptar una cotización vigente en estado 'Cotizado'.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (pedido.FechaVencimientoCotizacion.HasValue &&
                pedido.FechaVencimientoCotizacion.Value.Date < DateTime.Today)
            {
                TempData["ErrorEstado"] = "La cotización está vencida. Genere una nueva cotización.";

                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.CotizacionAceptada = true;
            pedido.FechaRespuestaCotizacion = DateTime.UtcNow;
            pedido.MotivoRechazoCotizacion = null;

            await _context.SaveChangesAsync();
            await _auditoriaService.RegistrarAsync(
                "AceptarCotizacion",
                "Cotizaciones",
                $"Pedido ID: {pedido.Id}. Cotización aceptada.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> RechazarCotizacion(int id, string? motivo)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos.FindAsync(id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (pedido.Estado != EstadosPedido.Cotizado ||
                !pedido.FechaCotizacion.HasValue)
            {
                TempData["ErrorEstado"] = "Solo se puede rechazar una cotización en estado 'Cotizado'.";

                return RedirectToAction(nameof(Details), new { id });
            }

            pedido.CotizacionAceptada = false;
            pedido.FechaRespuestaCotizacion = DateTime.UtcNow;

            pedido.MotivoRechazoCotizacion = string.IsNullOrWhiteSpace(motivo)
                ? "Rechazada por el cliente"
                : motivo.Trim();

            pedido.Estado = EstadosPedido.Cancelado;

            await _context.SaveChangesAsync();
            await _auditoriaService.RegistrarAsync(
                "RechazarCotizacion",
                "Cotizaciones",
                $"Pedido ID: {pedido.Id}. Cotización rechazada. Estado nuevo: {pedido.Estado}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> ConfirmarPedido(int id)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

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

            var estadoAnterior = pedido.Estado;
            pedido.Estado = EstadosPedido.Confirmado;

            await _context.SaveChangesAsync();
            await _auditoriaService.RegistrarAsync(
                "ConfirmarPedido",
                "Pedidos",
                $"Pedido ID: {pedido.Id}. Estado anterior: {estadoAnterior}. Estado nuevo: {pedido.Estado}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> AgregarDetalle(DetallePedido detalle)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos.FindAsync(detalle.PedidoId);

            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado))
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
                var prenda = await _context.Prendas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == detalle.PrendaId);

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

            await _auditoriaService.RegistrarAsync(
                "AgregarDetallePedido",
                "Pedidos",
                $"Pedido ID: {detalle.PedidoId}. Detalle ID: {detalle.Id}. Prenda ID: {detalle.PrendaId}. Cantidad: {detalle.Cantidad}. Subtotal: S/ {detalle.Subtotal:0.00}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id = detalle.PedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas")]
        public async Task<IActionResult> EliminarDetalle(int id, int pedidoId)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
            {
                return NotFound();
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado))
            {
                TempData["ErrorDetalle"] =
                    $"No se pueden quitar ítems cuando el pedido está en estado '{pedido.Estado}'.";

                return RedirectToAction(nameof(Details), new { id = pedidoId });
            }

            var detalle = pedido.Detalles
                .FirstOrDefault(d => d.Id == id);

            if (detalle == null)
            {
                TempData["ErrorDetalle"] = "El detalle del pedido no existe.";

                return RedirectToAction(nameof(Details), new { id = pedidoId });
            }

            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.PedidoId == pedidoId)
                .ToListAsync();

            var totalPagado = pagos.Sum(p => p.Monto);

            var nuevoTotal = pedido.Detalles
                .Where(d => d.Id != id)
                .Sum(d => _cotizacionService.CalcularSubtotalDetalle(d));

            if (nuevoTotal < totalPagado)
            {
                TempData["ErrorDetalle"] =
                    "No se puede eliminar la prenda porque el nuevo total del pedido sería inferior al importe pagado.";

                return RedirectToAction(nameof(Details), new { id = pedidoId });
            }

            pedido.Detalles.Remove(detalle);

            _context.DetallesPedido.Remove(detalle);

            _cotizacionService.RecalcularTotalesPedido(pedido, pagos);

            await _context.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "EliminarDetallePedido",
                "Pedidos",
                $"Pedido ID: {pedidoId}. Detalle ID: {id}. Prenda ID: {detalle.PrendaId}. Cantidad: {detalle.Cantidad}. Nuevo total: S/ {pedido.Total:0.00}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Details), new { id = pedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            if (nuevoEstado == EstadosPedido.Entregado &&
                !User.IsInRole("Administrador") &&
                !User.IsInRole("RecepcionVentas"))
            {
                return Forbid();
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            if (!EstadosValidos.Contains(nuevoEstado))
            {
                TempData["ErrorEstado"] =
                    "El estado seleccionado no es válido.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (!EsTransicionValida(pedido.Estado, nuevoEstado))
            {
                TempData["ErrorEstado"] =
                    $"No se puede cambiar de '{pedido.Estado}' a '{nuevoEstado}'.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (nuevoEstado == EstadosPedido.Confirmado ||
                (pedido.Estado == EstadosPedido.Cotizado &&
                 nuevoEstado == EstadosPedido.EnProduccion))
            {
                var error = await ValidarConfirmacionPedidoAsync(pedido);

                if (error != null)
                {
                    TempData["ErrorEstado"] = error;

                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            if (pedido.Estado == nuevoEstado)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            if (nuevoEstado == EstadosPedido.Entregado)
            {
                var errorCierre = await ValidarCierrePedidoAsync(pedido);

                if (errorCierre != null)
                {
                    TempData["ErrorEstado"] = errorCierre;

                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var estadoAnterior = pedido.Estado;
            pedido.Estado = nuevoEstado;

            await _context.SaveChangesAsync();

            if (nuevoEstado == EstadosPedido.Entregado)
            {
                var totalPrendas = pedido.Detalles
                    .Sum(d => (long)d.Cantidad);

                var saldoPendiente = pedido.Total - pedido.Adelanto;

                await _auditoriaService.RegistrarAsync(
                    "CerrarPedido",
                    "Pedidos",
                    $"Pedido ID: {pedido.Id}. " +
                    $"Cliente ID: {pedido.ClienteId}. " +
                    $"Estado anterior: {estadoAnterior}. " +
                    $"Estado nuevo: {nuevoEstado}. " +
                    $"Prendas entregadas: {totalPrendas}. " +
                    $"Total: S/ {pedido.Total:0.00}. " +
                    $"Total pagado: S/ {pedido.Adelanto:0.00}. " +
                    $"Saldo pendiente: S/ {saldoPendiente:0.00}. " +
                    "Entregas completas y conformidad confirmada.");
            }
            else
            {
                await _auditoriaService.RegistrarAsync(
                    nuevoEstado == EstadosPedido.Confirmado
                        ? "ConfirmarPedido"
                        : "CambiarEstadoPedido",
                    "Pedidos",
                    $"Pedido ID: {pedido.Id}. " +
                    $"Estado anterior: {estadoAnterior}. " +
                    $"Estado nuevo: {nuevoEstado}.");
            }

            await transaccion.CommitAsync();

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
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            var tienePagos = await _context.Pagos
                .AnyAsync(p => p.PedidoId == id);

            if (tienePagos)
            {
                TempData["ErrorPago"] =
                    "No se puede eliminar el pedido porque tiene pagos registrados.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (EstadosBloqueadosEdicion.Contains(pedido.Estado))
            {
                TempData["ErrorEstado"] =
                    $"No se puede eliminar un pedido en estado '{pedido.Estado}'.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var tieneOrdenProduccion = await _context.OrdenesProduccion
                .AnyAsync(o => o.PedidoId == id);

            if (tieneOrdenProduccion)
            {
                TempData["ErrorEstado"] =
                    "No se puede eliminar el pedido porque tiene una orden de producción asociada.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var tieneEntregas = await _context.Entregas
                .AnyAsync(e => e.PedidoId == id);

            if (tieneEntregas)
            {
                TempData["ErrorEstado"] =
                    "No se puede eliminar el pedido porque tiene entregas registradas.";

                return RedirectToAction(nameof(Details), new { id });
            }

            _context.DetallesPedido.RemoveRange(pedido.Detalles);
            _context.Pedidos.Remove(pedido);

            await _context.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "EliminarPedido",
                "Pedidos",
                $"Pedido ID: {id}. Cliente ID: {pedido.ClienteId}. Estado: {pedido.Estado}.");

            await transaccion.CommitAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
