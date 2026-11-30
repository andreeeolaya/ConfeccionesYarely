using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class TallasController : Controller
    {
        private readonly YarelyDbContext _context;

        public TallasController(YarelyDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Tallas.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(t =>
                    t.Codigo.Contains(filtro) ||
                    (t.Descripcion != null && t.Descripcion.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;
            var lista = await query.OrderBy(t => t.Codigo).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var talla = await _context.Tallas
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talla == null)
            {
                return NotFound();
            }

            return View(talla);
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public IActionResult Create()
        {
            return View(new Talla { Activo = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create(Talla talla)
        {
            if (!ModelState.IsValid)
            {
                return View(talla);
            }

            talla.Codigo = talla.Codigo.Trim().ToUpperInvariant();
            talla.Descripcion = string.IsNullOrWhiteSpace(talla.Descripcion) ? null : talla.Descripcion.Trim();

            _context.Add(talla);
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

            var talla = await _context.Tallas.FindAsync(id);
            if (talla == null)
            {
                return NotFound();
            }

            return View(talla);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int id, Talla talla)
        {
            if (id != talla.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(talla);
            }

            var existente = await _context.Tallas.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Codigo = talla.Codigo.Trim().ToUpperInvariant();
            existente.Descripcion = string.IsNullOrWhiteSpace(talla.Descripcion) ? null : talla.Descripcion.Trim();
            existente.Activo = talla.Activo;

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

            var talla = await _context.Tallas
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talla == null)
            {
                return NotFound();
            }

            return View(talla);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var talla = await _context.Tallas.FindAsync(id);
            if (talla != null)
            {
                _context.Tallas.Remove(talla);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
