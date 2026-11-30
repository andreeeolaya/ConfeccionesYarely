using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class CategoriasPrendaController : Controller
    {
        private readonly YarelyDbContext _context;

        public CategoriasPrendaController(YarelyDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.CategoriasPrenda.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(cp =>
                    cp.Nombre.Contains(filtro) ||
                    (cp.Descripcion != null && cp.Descripcion.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;
            var lista = await query.OrderBy(cp => cp.Nombre).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var categoria = await _context.CategoriasPrenda
                .AsNoTracking()
                .FirstOrDefaultAsync(cp => cp.Id == id);

            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public IActionResult Create()
        {
            return View(new CategoriaPrenda { Activo = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create(CategoriaPrenda categoria)
        {
            if (!ModelState.IsValid)
            {
                return View(categoria);
            }

            categoria.Nombre = categoria.Nombre.Trim();
            categoria.Descripcion = string.IsNullOrWhiteSpace(categoria.Descripcion) ? null : categoria.Descripcion.Trim();

            _context.Add(categoria);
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

            var categoria = await _context.CategoriasPrenda.FindAsync(id);
            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int id, CategoriaPrenda categoria)
        {
            if (id != categoria.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(categoria);
            }

            var existente = await _context.CategoriasPrenda.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Nombre = categoria.Nombre.Trim();
            existente.Descripcion = string.IsNullOrWhiteSpace(categoria.Descripcion) ? null : categoria.Descripcion.Trim();
            existente.Activo = categoria.Activo;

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

            var categoria = await _context.CategoriasPrenda
                .AsNoTracking()
                .FirstOrDefaultAsync(cp => cp.Id == id);

            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categoria = await _context.CategoriasPrenda.FindAsync(id);
            if (categoria != null)
            {
                _context.CategoriasPrenda.Remove(categoria);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
