using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class ColoresController : Controller
    {
        private readonly YarelyDbContext _context;

        public ColoresController(YarelyDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Colores.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(c =>
                    c.Nombre.Contains(filtro) ||
                    (c.CodigoHex != null && c.CodigoHex.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;
            var lista = await query.OrderBy(c => c.Nombre).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var color = await _context.Colores
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (color == null)
            {
                return NotFound();
            }

            return View(color);
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public IActionResult Create()
        {
            return View(new Color { Activo = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create(Color color)
        {
            if (!ModelState.IsValid)
            {
                return View(color);
            }

            color.Nombre = color.Nombre.Trim();
            color.CodigoHex = string.IsNullOrWhiteSpace(color.CodigoHex) ? null : color.CodigoHex.Trim();

            _context.Add(color);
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

            var color = await _context.Colores.FindAsync(id);
            if (color == null)
            {
                return NotFound();
            }

            return View(color);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int id, Color color)
        {
            if (id != color.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(color);
            }

            var existente = await _context.Colores.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Nombre = color.Nombre.Trim();
            existente.CodigoHex = string.IsNullOrWhiteSpace(color.CodigoHex) ? null : color.CodigoHex.Trim();
            existente.Activo = color.Activo;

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

            var color = await _context.Colores
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (color == null)
            {
                return NotFound();
            }

            return View(color);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var color = await _context.Colores.FindAsync(id);
            if (color != null)
            {
                _context.Colores.Remove(color);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
