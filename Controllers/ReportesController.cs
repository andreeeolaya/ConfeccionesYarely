using ConfeccionesYarely.Data;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
    public class ReportesController : Controller
    {
        private readonly YarelyDbContext _context;

        public ReportesController(YarelyDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (User.IsInRole("Produccion") &&
                !User.IsInRole("Administrador") &&
                !User.IsInRole("RecepcionVentas"))
            {
                return RedirectToAction(nameof(Produccion));
            }

            return RedirectToAction(nameof(Pedidos));
        }

        // ==========================================
        // REPORTE DE PEDIDOS CON FILTROS
        // ==========================================

        [Authorize(Roles = "Administrador,RecepcionVentas")]
        [HttpGet]
        public async Task<IActionResult> Pedidos(
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int? clienteId,
            string? estado)
        {
            var estadosPermitidos = new[]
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

            var clientes = await _context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new
                {
                    c.Id,
                    c.Nombre
                })
                .ToListAsync();

            estado = string.IsNullOrWhiteSpace(estado)
                ? null
                : estado.Trim();

            var modelo = new ReportePedidosViewModel
            {
                FechaDesde = fechaDesde?.Date,

                FechaHasta = fechaHasta?.Date,

                ClienteId = clienteId,

                Estado = estado,

                Clientes = clientes
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Nombre
                    })
                    .ToList(),

                Estados = estadosPermitidos
                    .Select(e => new SelectListItem
                    {
                        Value = e,
                        Text = e
                    })
                    .ToList()
            };

            // VALIDACIÓN DE FILTROS

            if (fechaDesde.HasValue &&
                fechaHasta.HasValue &&
                fechaDesde.Value.Date > fechaHasta.Value.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha desde no puede ser mayor que la fecha hasta.");
            }

            if (clienteId.HasValue &&
                !clientes.Any(c => c.Id == clienteId.Value))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El cliente seleccionado no es válido.");
            }

            if (estado != null &&
                !estadosPermitidos.Contains(estado))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El estado seleccionado no es válido.");
            }

            var fechaMinima = new DateTime(1900, 1, 1);
            var fechaMaxima = new DateTime(9998, 12, 31);

            if ((fechaDesde.HasValue &&
                 (fechaDesde.Value.Date < fechaMinima ||
                  fechaDesde.Value.Date > fechaMaxima)) ||
                (fechaHasta.HasValue &&
                 (fechaHasta.Value.Date < fechaMinima ||
                  fechaHasta.Value.Date > fechaMaxima)))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Las fechas seleccionadas están fuera del rango permitido.");
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            // CONSULTA BASE

            var consulta = _context.Pedidos
                .AsNoTracking();

            // FILTRO POR FECHA DE REGISTRO
            // Conversión de hora de Perú a UTC

            if (fechaDesde.HasValue)
            {
                var desdeUtc = fechaDesde.Value.Date
                    .AddHours(5);

                consulta = consulta.Where(p =>
                    p.FechaRegistro >= desdeUtc);
            }

            if (fechaHasta.HasValue)
            {
                var hastaUtc = fechaHasta.Value.Date
                    .AddDays(1)
                    .AddHours(5);

                consulta = consulta.Where(p =>
                    p.FechaRegistro < hastaUtc);
            }

            // FILTRO POR CLIENTE

            if (clienteId.HasValue)
            {
                consulta = consulta.Where(p =>
                    p.ClienteId == clienteId.Value);
            }

            // FILTRO POR ESTADO

            if (!string.IsNullOrWhiteSpace(estado))
            {
                consulta = consulta.Where(p =>
                    p.Estado == estado);
            }

            // GENERAR RESULTADOS

            modelo.Pedidos = await consulta
                .OrderByDescending(p => p.FechaRegistro)
                .ThenByDescending(p => p.Id)
                .Select(p => new ReportePedidoItemViewModel
                {
                    Id = p.Id,

                    Cliente = p.Cliente != null
                        ? p.Cliente.Nombre
                        : "Sin cliente",

                    FechaRegistro = p.FechaRegistro,

                    FechaEntrega = p.FechaEntrega,

                    Estado = p.Estado,

                    Total = p.Total,

                    PrendasSolicitadas = p.Detalles
                        .Sum(d => (int?)d.Cantidad) ?? 0,

                    PrendasEntregadas = _context.Entregas
                        .Where(e => e.PedidoId == p.Id)
                        .Sum(e => (int?)e.CantidadEntregada) ?? 0,

                    TotalPagado = _context.Pagos
                        .Where(pg => pg.PedidoId == p.Id)
                        .Sum(pg => (decimal?)pg.Monto) ?? 0m
                })
                .ToListAsync();

            return View(modelo);
        }

        // ==========================================
        // REPORTE DE PRODUCCIÓN
        // ==========================================

        [Authorize(Roles = "Administrador,Produccion")]
        [HttpGet]
        public async Task<IActionResult> Produccion()
        {
            var ordenes = await _context.OrdenesProduccion
                .AsNoTracking()
                .OrderByDescending(o => o.FechaCreacion)
                .ThenByDescending(o => o.Id)
                .Select(o => new ReporteProduccionItemViewModel
                {
                    Id = o.Id,

                    PedidoId = o.PedidoId,

                    Cliente = o.Pedido != null &&
                              o.Pedido.Cliente != null
                        ? o.Pedido.Cliente.Nombre
                        : "Sin cliente",

                    Estado = o.Estado,

                    ResponsableId = o.ResponsableId,

                    Responsable = o.Responsable != null
                        ? o.Responsable.NombreCompleto
                        : "Sin asignar",

                    FechaCreacion = o.FechaCreacion,

                    FechaInicio = o.FechaInicio,

                    FechaFin = o.FechaFin,

                    TotalTareas = o.Avances.Count(),

                    TareasCompletadas = o.Avances
                        .Count(a => a.Porcentaje == 100),

                    TareasAsignadas = o.Avances
                        .Count(a => a.OperarioId != null),

                    AvancePromedio = o.Avances
                        .Average(a => (double?)a.Porcentaje) ?? 0
                })
                .ToListAsync();

            var modelo = new ReporteProduccionViewModel
            {
                Ordenes = ordenes
            };

            return View(modelo);
        }

        // ==========================================
        // REPORTE DE CUMPLIMIENTO DE PLAZOS
        // ==========================================

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        [HttpGet]
        public async Task<IActionResult> Plazos()
        {
            var fechaConsulta = DateTime.UtcNow
                .AddHours(-5)
                .Date;

            var pedidos = await _context.Pedidos
                .AsNoTracking()
                .OrderBy(p => p.FechaEntrega)
                .ThenBy(p => p.Id)
                .Select(p => new
                {
                    p.Id,

                    Cliente = p.Cliente != null
                        ? p.Cliente.Nombre
                        : "Sin cliente",

                    p.Estado,

                    FechaProgramada = p.FechaEntrega,

                    PrendasSolicitadas = p.Detalles
                        .Sum(d => (int?)d.Cantidad) ?? 0,

                    PrendasEntregadas = _context.Entregas
                        .Where(e => e.PedidoId == p.Id)
                        .Sum(e => (int?)e.CantidadEntregada) ?? 0,

                    UltimaEntrega = _context.Entregas
                        .Where(e => e.PedidoId == p.Id)
                        .Max(e => (DateTime?)e.FechaEntrega),

                    EntregaCompleta = p.Detalles.Any() &&
                        !p.Detalles.Any(d =>
                            d.Cantidad <= 0 ||
                            d.Cantidad !=
                                (_context.Entregas
                                    .Where(e =>
                                        e.PedidoId == p.Id &&
                                        e.DetallePedidoId == d.Id)
                                    .Sum(e =>
                                        (int?)e.CantidadEntregada) ?? 0))
                })
                .ToListAsync();

            var modelo = new ReportePlazosViewModel
            {
                FechaConsulta = fechaConsulta,

                Pedidos = pedidos
                    .Select(p => new ReportePlazoItemViewModel
                    {
                        Id = p.Id,

                        Cliente = p.Cliente,

                        Estado = p.Estado,

                        FechaProgramada = p.FechaProgramada.Date,

                        FechaConsulta = fechaConsulta,

                        PrendasSolicitadas = p.PrendasSolicitadas,

                        PrendasEntregadas = p.PrendasEntregadas,

                        EntregaCompleta = p.EntregaCompleta,

                        FechaEntregaReal = p.EntregaCompleta &&
                                           p.UltimaEntrega.HasValue
                            ? p.UltimaEntrega.Value
                                .AddHours(-5).Date
                            : (DateTime?)null
                    })
                    .ToList()
            };

            return View(modelo);
        }

        // ==========================================
        // REPORTE DE MATERIALES
        // ==========================================

        [Authorize(Roles = "Administrador,Produccion")]
        [HttpGet]
        public async Task<IActionResult> Materiales()
        {
            var materiales = await _context.Materiales
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .ThenBy(m => m.Id)
                .Select(m => new ReporteMaterialItemViewModel
                {
                    Id = m.Id,

                    Codigo = m.Codigo,

                    Nombre = m.Nombre,

                    UnidadMedida = m.UnidadMedida,

                    StockActual = m.StockActual,

                    StockMinimo = m.StockMinimo,

                    CostoUnitario = m.CostoUnitario,

                    Activo = m.Activo,

                    CantidadConsumida = m.Consumos
                        .Sum(c => (decimal?)c.Cantidad) ?? 0m,

                    CostoConsumo = m.Consumos
                        .Sum(c => (decimal?)
                            (c.Cantidad * c.CostoUnitario)) ?? 0m,

                    NumeroConsumos = m.Consumos.Count()
                })
                .ToListAsync();

            var modelo = new ReporteMaterialesViewModel
            {
                Materiales = materiales
            };

            return View(modelo);
        }

        // ==========================================
        // REPORTE DE INVENTARIO
        // ==========================================

        [Authorize(Roles = "Administrador,Produccion")]
        [HttpGet]
        public async Task<IActionResult> Inventario()
        {
            var movimientos = await _context.MovimientosInventario
                .AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => new ReporteMovimientoItemViewModel
                {
                    Id = m.Id,

                    MaterialId = m.MaterialId,

                    Codigo = m.Material != null
                        ? m.Material.Codigo
                        : "-",

                    Material = m.Material != null
                        ? m.Material.Nombre
                        : "Sin material",

                    UnidadMedida = m.Material != null
                        ? m.Material.UnidadMedida
                        : "-",

                    Tipo = m.Tipo,

                    Cantidad = m.Cantidad,

                    StockAnterior = m.StockAnterior,

                    StockNuevo = m.StockNuevo,

                    Fecha = m.Fecha,

                    CompraId = m.CompraId,

                    OrdenProduccionId = m.OrdenProduccionId,

                    Motivo = m.Motivo
                })
                .ToListAsync();

            var materiales = await _context.Materiales
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new ReporteStockItemViewModel
                {
                    Id = m.Id,

                    Codigo = m.Codigo,

                    Nombre = m.Nombre,

                    UnidadMedida = m.UnidadMedida,

                    StockActual = m.StockActual
                })
                .ToListAsync();

            var movimientosPorMaterial = movimientos
                .ToLookup(m => m.MaterialId);

            foreach (var material in materiales)
            {
                var historial = movimientosPorMaterial[material.Id]
                    .OrderBy(m => m.Id)
                    .ToList();

                decimal stockEsperado = 0m;

                foreach (var movimiento in historial)
                {
                    movimiento.SecuenciaCorrecta =
                        movimiento.StockAnterior == stockEsperado;

                    stockEsperado = movimiento.StockNuevo;
                }

                material.TotalMovimientos = historial.Count;

                material.StockSegunMovimientos = stockEsperado;

                material.HistorialConsistente =
                    historial.All(m => m.EsConsistente);
            }

            var modelo = new ReporteInventarioViewModel
            {
                Movimientos = movimientos
                    .OrderByDescending(m => m.Fecha)
                    .ThenByDescending(m => m.Id)
                    .ToList(),

                Materiales = materiales
            };

            return View(modelo);
        }

        // ==========================================
        // REPORTE DE COMPRAS
        // ==========================================

        [Authorize(Roles = "Administrador,Produccion")]
        [HttpGet]
        public async Task<IActionResult> Compras()
        {
            var compras = await _context.Compras
                .AsNoTracking()
                .OrderByDescending(c => c.FechaCompra)
                .ThenByDescending(c => c.Id)
                .Select(c => new ReporteCompraItemViewModel
                {
                    Id = c.Id,

                    ProveedorId = c.ProveedorId,

                    Proveedor = c.Proveedor != null
                        ? c.Proveedor.Nombre
                        : "Sin proveedor",

                    FechaCompra = c.FechaCompra,

                    Estado = c.Estado,

                    Total = c.Total,

                    Observaciones = c.Observaciones,

                    Detalles = c.Detalles
                        .OrderBy(d => d.Id)
                        .Select(d => new ReporteDetalleCompraViewModel
                        {
                            MaterialId = d.MaterialId,

                            Material = d.Material != null
                                ? d.Material.Nombre
                                : "Sin material",

                            UnidadMedida = d.Material != null
                                ? d.Material.UnidadMedida
                                : "-",

                            Cantidad = d.Cantidad,

                            PrecioUnitario = d.PrecioUnitario,

                            Subtotal = d.Subtotal
                        })
                        .ToList()
                })
                .ToListAsync();

            var movimientos = await _context.MovimientosInventario
                .AsNoTracking()
                .Where(m => m.CompraId.HasValue)
                .Select(m => new
                {
                    m.CompraId,

                    Movimiento = new ReporteMovimientoCompraViewModel
                    {
                        MaterialId = m.MaterialId,

                        Tipo = m.Tipo,

                        Cantidad = m.Cantidad,

                        StockAnterior = m.StockAnterior,

                        StockNuevo = m.StockNuevo,

                        OrdenProduccionId = m.OrdenProduccionId
                    }
                })
                .ToListAsync();

            var movimientosPorCompra = movimientos
                .ToLookup(m => m.CompraId);

            foreach (var compra in compras)
            {
                compra.Movimientos = movimientosPorCompra[compra.Id]
                    .Select(m => m.Movimiento)
                    .ToList();
            }

            var modelo = new ReporteComprasViewModel
            {
                Compras = compras,

                TotalProveedoresRegistrados =
                    await _context.Proveedores.CountAsync()
            };

            return View(modelo);
        }
        // ==========================================
        // REPORTE DE PAGOS CON FILTROS
        // ==========================================

        [Authorize(Roles = "Administrador,RecepcionVentas")]
        [HttpGet]
        public async Task<IActionResult> Pagos(
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int? clienteId,
            string? tipoPago,
            string? metodo)
        {
            var tiposPermitidos = new[]
            {
                "Anticipo",
                "Abono",
                "Pago final"
            };

            var metodosPermitidos = new[]
            {
                "Efectivo",
                "Yape / Plin",
                "Transferencia",
                "Tarjeta"
            };

            var clientes = await _context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new
                {
                    c.Id,
                    c.Nombre
                })
                .ToListAsync();

            tipoPago = string.IsNullOrWhiteSpace(tipoPago)
                ? null
                : tipoPago.Trim();

            metodo = string.IsNullOrWhiteSpace(metodo)
                ? null
                : metodo.Trim();

            var modelo = new ReportePagosViewModel
            {
                FechaDesde = fechaDesde?.Date,

                FechaHasta = fechaHasta?.Date,

                ClienteId = clienteId,

                TipoPago = tipoPago,

                Metodo = metodo,

                Clientes = clientes
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Nombre
                    })
                    .ToList(),

                TiposPago = tiposPermitidos
                    .Select(t => new SelectListItem
                    {
                        Value = t,
                        Text = t
                    })
                    .ToList(),

                MetodosPago = metodosPermitidos
                    .Select(m => new SelectListItem
                    {
                        Value = m,
                        Text = m
                    })
                    .ToList()
            };

            // VALIDACIÓN DE FILTROS

            if (fechaDesde.HasValue &&
                fechaHasta.HasValue &&
                fechaDesde.Value.Date > fechaHasta.Value.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha desde no puede ser mayor que la fecha hasta.");
            }

            if (clienteId.HasValue &&
                !clientes.Any(c => c.Id == clienteId.Value))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El cliente seleccionado no es válido.");
            }

            if (tipoPago != null &&
                !tiposPermitidos.Contains(tipoPago))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El tipo de pago seleccionado no es válido.");
            }

            if (metodo != null &&
                !metodosPermitidos.Contains(metodo))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El método de pago seleccionado no es válido.");
            }

            var fechaMinima = new DateTime(1900, 1, 1);
            var fechaMaxima = new DateTime(9998, 12, 31);

            if ((fechaDesde.HasValue &&
                 (fechaDesde.Value.Date < fechaMinima ||
                  fechaDesde.Value.Date > fechaMaxima)) ||
                (fechaHasta.HasValue &&
                 (fechaHasta.Value.Date < fechaMinima ||
                  fechaHasta.Value.Date > fechaMaxima)))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Las fechas seleccionadas están fuera del rango permitido.");
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            // CONSULTA COMPLETA DE PAGOS

            var consultaPagos = _context.Pagos
                .AsNoTracking();

            // El cliente delimita el alcance financiero.

            if (clienteId.HasValue)
            {
                consultaPagos = consultaPagos.Where(p =>
                    p.Pedido != null &&
                    p.Pedido.ClienteId == clienteId.Value);
            }

            var todosLosPagos = await consultaPagos
                .OrderByDescending(p => p.FechaPago)
                .ThenByDescending(p => p.Id)
                .Select(p => new ReportePagoItemViewModel
                {
                    Id = p.Id,

                    PedidoId = p.PedidoId,

                    Cliente = p.Pedido != null &&
                              p.Pedido.Cliente != null
                        ? p.Pedido.Cliente.Nombre
                        : "Sin cliente",

                    FechaPago = p.FechaPago,

                    TipoPago = p.TipoPago,

                    Metodo = p.Metodo,

                    Monto = p.Monto,

                    NumeroReferencia = p.NumeroReferencia,

                    RegistradoPorId = p.RegistradoPorId,

                    Responsable = p.RegistradoPor != null
                        ? p.RegistradoPor.NombreCompleto
                        : "Sin responsable registrado",

                    Observacion = p.Observacion
                })
                .ToListAsync();

            // CONVERSIÓN A HORARIO PERUANO

            foreach (var pago in todosLosPagos)
            {
                pago.FechaPago = pago.FechaPago.AddHours(-5);
            }

            // CONSULTA DE PEDIDOS

            var consultaPedidos = _context.Pedidos
                .AsNoTracking();

            if (clienteId.HasValue)
            {
                consultaPedidos = consultaPedidos.Where(p =>
                    p.ClienteId == clienteId.Value);
            }

            modelo.Pedidos = await consultaPedidos
                .OrderByDescending(p => p.FechaRegistro)
                .ThenByDescending(p => p.Id)
                .Select(p => new ReporteSaldoPedidoViewModel
                {
                    Id = p.Id,

                    Cliente = p.Cliente != null
                        ? p.Cliente.Nombre
                        : "Sin cliente",

                    Estado = p.Estado,

                    Total = p.Total,

                    TotalDetalles = p.Detalles
                        .Sum(d => (decimal?)d.Subtotal) ?? 0m,

                    AdelantoRegistrado = p.Adelanto
                })
                .ToListAsync();

            // CALCULAR SALDOS REALES ANTES DE FILTRAR

            var pagosPorPedido = todosLosPagos
                .ToLookup(p => p.PedidoId);

            foreach (var pedido in modelo.Pedidos)
            {
                var historial = pagosPorPedido[pedido.Id];

                pedido.TotalPagado =
                    historial.Sum(p => p.Monto);

                pedido.NumeroPagos =
                    historial.Count();
            }

            modelo.PagosInconsistentesAcumulados =
                todosLosPagos.Count(p => !p.EsConsistente);

            // FILTROS DEL HISTORIAL DE PAGOS

            IEnumerable<ReportePagoItemViewModel> pagosFiltrados =
                todosLosPagos;

            if (fechaDesde.HasValue)
            {
                pagosFiltrados = pagosFiltrados.Where(p =>
                    p.FechaPago.Date >= fechaDesde.Value.Date);
            }

            if (fechaHasta.HasValue)
            {
                pagosFiltrados = pagosFiltrados.Where(p =>
                    p.FechaPago.Date <= fechaHasta.Value.Date);
            }

            if (tipoPago != null)
            {
                pagosFiltrados = pagosFiltrados.Where(p =>
                    p.TipoPago == tipoPago);
            }

            if (metodo != null)
            {
                pagosFiltrados = pagosFiltrados.Where(p =>
                    p.Metodo == metodo);
            }

            modelo.Pagos = pagosFiltrados
                .ToList();

            return View(modelo);
        }
    }
}