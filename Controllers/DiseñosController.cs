using System.Security.Claims;
using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class DiseñosController : Controller
    {
        private readonly YarelyDbContext _context;

        public DiseñosController(YarelyDbContext context)
        {
            _context = context;
        }

        private int? ObtenerUsuarioIdActual()
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("IdUsuario");

            return int.TryParse(valor, out var id) ? id : null;
        }

        private bool PuedeAprobarDiseño()
        {
            var rolClaim = User.FindFirstValue(ClaimTypes.Role)
                ?? User.FindFirstValue("IdRol");

            if (int.TryParse(rolClaim, out var rolId))
            {
                return rolId == RolIds.Administrador || rolId == RolIds.Produccion;
            }

            return User.IsInRole("Administrador") || User.IsInRole("Produccion");
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Diseños
                .Include(d => d.AprobadoPor)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(d =>
                    d.Nombre.Contains(filtro) ||
                    (d.Descripcion != null && d.Descripcion.Contains(filtro)) ||
                    (d.Referencia != null && d.Referencia.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;
            var lista = await query.OrderByDescending(d => d.Id).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var diseño = await _context.Diseños
                .Include(d => d.AprobadoPor)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (diseño == null)
            {
                return NotFound();
            }

            return View(diseño);
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public IActionResult Create()
        {
            return View(new Diseño { Activo = true, Aprobado = false });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create(Diseño diseño)
        {
            if (!ModelState.IsValid)
            {
                return View(diseño);
            }

            diseño.Nombre = diseño.Nombre.Trim();
            diseño.Descripcion = string.IsNullOrWhiteSpace(diseño.Descripcion) ? null : diseño.Descripcion.Trim();
            diseño.Referencia = string.IsNullOrWhiteSpace(diseño.Referencia) ? null : diseño.Referencia.Trim();

            if (diseño.Aprobado)
            {
                if (!PuedeAprobarDiseño())
                {
                    ModelState.AddModelError(nameof(diseño.Aprobado), "No tiene permiso para aprobar diseños.");
                    return View(diseño);
                }

                diseño.FechaAprobacion = diseño.FechaAprobacion ?? DateTime.UtcNow;
                diseño.AprobadoPorId = ObtenerUsuarioIdActual();
            }
            else
            {
                diseño.FechaAprobacion = null;
                diseño.AprobadoPorId = null;
            }

            _context.Add(diseño);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var diseño = await _context.Diseños.FindAsync(id);
            if (diseño == null)
            {
                return NotFound();
            }

            return View(diseño);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int id, Diseño diseño)
        {
            if (id != diseño.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(diseño);
            }

            var existente = await _context.Diseños.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Nombre = diseño.Nombre.Trim();
            existente.Descripcion = string.IsNullOrWhiteSpace(diseño.Descripcion) ? null : diseño.Descripcion.Trim();
            existente.Referencia = string.IsNullOrWhiteSpace(diseño.Referencia) ? null : diseño.Referencia.Trim();
            existente.Activo = diseño.Activo;

            if (diseño.Aprobado)
            {
                if (!existente.Aprobado && !PuedeAprobarDiseño())
                {
                    ModelState.AddModelError(nameof(diseño.Aprobado), "No tiene permiso para aprobar diseños.");
                    return View(diseño);
                }

                existente.Aprobado = true;
                existente.FechaAprobacion = existente.FechaAprobacion ?? diseño.FechaAprobacion ?? DateTime.UtcNow;
                existente.AprobadoPorId = existente.AprobadoPorId ?? ObtenerUsuarioIdActual();
            }
            else
            {
                existente.Aprobado = false;
                existente.FechaAprobacion = null;
                existente.AprobadoPorId = null;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Aprobar(int id)
        {
            if (!PuedeAprobarDiseño())
            {
                return Forbid();
            }

            var diseño = await _context.Diseños.FindAsync(id);
            if (diseño == null)
            {
                return NotFound();
            }

            diseño.Aprobado = true;
            diseño.FechaAprobacion = DateTime.UtcNow;
            diseño.AprobadoPorId = ObtenerUsuarioIdActual();
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var diseño = await _context.Diseños
                .Include(d => d.AprobadoPor)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (diseño == null)
            {
                return NotFound();
            }

            return View(diseño);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var diseño = await _context.Diseños.FindAsync(id);
            if (diseño != null)
            {
                _context.Diseños.Remove(diseño);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
