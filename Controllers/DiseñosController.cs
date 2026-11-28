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

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Diseños.AsNoTracking().AsQueryable();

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
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);

            if (diseño == null)
            {
                return NotFound();
            }

            return View(diseño);
        }

        public IActionResult Create()
        {
            return View(new Diseño { Activo = true, Aprobado = false });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Diseño diseño)
        {
            if (!ModelState.IsValid)
            {
                return View(diseño);
            }

            diseño.Nombre = diseño.Nombre.Trim();
            diseño.Descripcion = string.IsNullOrWhiteSpace(diseño.Descripcion) ? null : diseño.Descripcion.Trim();
            diseño.Referencia = string.IsNullOrWhiteSpace(diseño.Referencia) ? null : diseño.Referencia.Trim();

            if (diseño.Aprobado && diseño.FechaAprobacion == null)
            {
                diseño.FechaAprobacion = DateTime.UtcNow;
            }
            else if (!diseño.Aprobado)
            {
                diseño.FechaAprobacion = null;
            }

            _context.Add(diseño);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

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
            existente.Aprobado = diseño.Aprobado;
            existente.Activo = diseño.Activo;

            if (diseño.Aprobado)
            {
                existente.FechaAprobacion = existente.FechaAprobacion ?? diseño.FechaAprobacion ?? DateTime.UtcNow;
            }
            else
            {
                existente.FechaAprobacion = null;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aprobar(int id)
        {
            var diseño = await _context.Diseños.FindAsync(id);
            if (diseño == null)
            {
                return NotFound();
            }

            diseño.Aprobado = true;
            diseño.FechaAprobacion = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var diseño = await _context.Diseños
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
