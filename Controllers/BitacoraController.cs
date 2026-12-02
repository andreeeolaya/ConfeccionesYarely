using ConfeccionesYarely.Data;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class BitacoraController : Controller
    {
        private readonly YarelyDbContext _context;

        private const int TamanoPagina = 20;

        public BitacoraController(YarelyDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            int? usuarioId,
            string? modulo,
            string? accion,
            string? buscar,
            int pagina = 1)
        {
            modulo = string.IsNullOrWhiteSpace(modulo)
                ? null
                : modulo.Trim();

            accion = string.IsNullOrWhiteSpace(accion)
                ? null
                : accion.Trim();

            buscar = string.IsNullOrWhiteSpace(buscar)
                ? null
                : buscar.Trim();

            var modelo = new BitacoraViewModel
            {
                FechaDesde = fechaDesde?.Date,
                FechaHasta = fechaHasta?.Date,
                UsuarioId = usuarioId,
                Modulo = modulo,
                Accion = accion,
                Buscar = buscar,
                RegistrosPorPagina = TamanoPagina
            };

            // CONSULTA BASE

            var consultaBase = _context.Bitacoras
                .AsNoTracking();

            // INDICADORES GENERALES

            modelo.TotalRegistros =
                await consultaBase.CountAsync();

            modelo.TotalUsuarios =
                await consultaBase
                    .Where(b => b.IdUsuario != null)
                    .Select(b => b.IdUsuario)
                    .Distinct()
                    .CountAsync();

            modelo.TotalModulos =
                await consultaBase
                    .Select(b => b.Modulo)
                    .Distinct()
                    .CountAsync();

            // CARGAR USUARIOS

            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.NombreCompleto)
                .Select(u => new
                {
                    u.IdUsuario,
                    u.NombreCompleto,
                    u.NombreUsuario
                })
                .ToListAsync();

            modelo.Usuarios = usuarios
                .Select(u => new SelectListItem
                {
                    Value = u.IdUsuario.ToString(),
                    Text = $"{u.NombreCompleto} ({u.NombreUsuario})"
                })
                .ToList();

            // CARGAR MÓDULOS

            var modulos = await consultaBase
                .Select(b => b.Modulo)
                .Distinct()
                .OrderBy(m => m)
                .ToListAsync();

            modelo.Modulos = modulos
                .Select(m => new SelectListItem
                {
                    Value = m,
                    Text = m
                })
                .ToList();

            // CARGAR ACCIONES

            var acciones = await consultaBase
                .Select(b => b.Accion)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            modelo.Acciones = acciones
                .Select(a => new SelectListItem
                {
                    Value = a,
                    Text = a
                })
                .ToList();

            // VALIDAR FILTROS

            if (fechaDesde.HasValue &&
                fechaHasta.HasValue &&
                fechaDesde.Value.Date > fechaHasta.Value.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha desde no puede ser mayor que la fecha hasta.");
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
                    "Las fechas están fuera del rango permitido.");
            }

            if (usuarioId.HasValue &&
                !usuarios.Any(u => u.IdUsuario == usuarioId.Value))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El usuario seleccionado no es válido.");
            }

            if (modulo != null && !modulos.Contains(modulo))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El módulo seleccionado no es válido.");
            }

            if (accion != null && !acciones.Contains(accion))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La acción seleccionada no es válida.");
            }

            if (buscar?.Length > 100)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La búsqueda no puede superar los 100 caracteres.");
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            // APLICAR FILTROS

            var consulta = consultaBase;

            // Las fechas se seleccionan en horario peruano.
            // Los registros se almacenan en UTC.

            if (fechaDesde.HasValue)
            {
                var desdeUtc = fechaDesde.Value.Date.AddHours(5);

                consulta = consulta.Where(b =>
                    b.FechaRegistro >= desdeUtc);
            }

            if (fechaHasta.HasValue)
            {
                var hastaUtc = fechaHasta.Value.Date
                    .AddDays(1)
                    .AddHours(5);

                consulta = consulta.Where(b =>
                    b.FechaRegistro < hastaUtc);
            }

            if (usuarioId.HasValue)
            {
                consulta = consulta.Where(b =>
                    b.IdUsuario == usuarioId.Value);
            }

            if (modulo != null)
            {
                consulta = consulta.Where(b =>
                    b.Modulo == modulo);
            }

            if (accion != null)
            {
                consulta = consulta.Where(b =>
                    b.Accion == accion);
            }

            if (buscar != null)
            {
                consulta = consulta.Where(b =>
                    b.Accion.Contains(buscar) ||
                    b.Modulo.Contains(buscar) ||
                    (b.Descripcion != null &&
                     b.Descripcion.Contains(buscar)) ||
                    (b.DireccionIp != null &&
                     b.DireccionIp.Contains(buscar)) ||
                    (b.Usuario != null &&
                     (b.Usuario.NombreCompleto.Contains(buscar) ||
                      b.Usuario.NombreUsuario.Contains(buscar))));
            }

            // CONTAR RESULTADOS FILTRADOS

            modelo.TotalFiltrados =
                await consulta.CountAsync();

            modelo.PaginaActual = Math.Clamp(
                pagina,
                1,
                modelo.TotalPaginas);

            // CONSULTAR ÚNICAMENTE LA PÁGINA SOLICITADA

            modelo.Registros = await consulta
                .OrderByDescending(b => b.FechaRegistro)
                .ThenByDescending(b => b.IdBitacora)
                .Skip((modelo.PaginaActual - 1) * TamanoPagina)
                .Take(TamanoPagina)
                .Select(b => new BitacoraItemViewModel
                {
                    IdBitacora = b.IdBitacora,

                    IdUsuario = b.IdUsuario,

                    Usuario = b.Usuario != null
                        ? b.Usuario.NombreCompleto
                        : "Sin usuario identificado",

                    NombreUsuario = b.Usuario != null
                        ? b.Usuario.NombreUsuario
                        : string.Empty,

                    Accion = b.Accion,

                    Modulo = b.Modulo,

                    Descripcion = b.Descripcion,

                    DireccionIp = b.DireccionIp,

                    FechaRegistro = b.FechaRegistro
                })
                .ToListAsync();

            return View(modelo);
        }
    }
}
