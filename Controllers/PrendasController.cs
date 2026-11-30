using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class PrendasController : Controller
    {
        private readonly YarelyDbContext _context;

        public PrendasController(YarelyDbContext context)
        {
            _context = context;
        }

        private async Task CargarCategoriasAsync(int? seleccionadaId = null)
        {
            var categorias = await _context.CategoriasPrenda
                .AsNoTracking()
                .Where(cp => cp.Activo || cp.Id == seleccionadaId)
                .OrderBy(cp => cp.Nombre)
                .ToListAsync();

            ViewBag.Categorias = new SelectList(categorias, "Id", "Nombre", seleccionadaId);
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Prendas
                .Include(p => p.CategoriaPrenda)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(p =>
                    p.Nombre.Contains(filtro) ||
                    (p.Descripcion != null && p.Descripcion.Contains(filtro)) ||
                    (p.CategoriaPrenda != null && p.CategoriaPrenda.Nombre.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;
            var lista = await query.OrderBy(p => p.Nombre).ToListAsync();
            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var prenda = await _context.Prendas
                .Include(p => p.CategoriaPrenda)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prenda == null)
            {
                return NotFound();
            }

            return View(prenda);
        }

        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create()
        {
            await CargarCategoriasAsync();
            return View(new Prenda { Activo = true, PrecioBase = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Create(Prenda prenda)
        {
            if (!ModelState.IsValid)
            {
                await CargarCategoriasAsync(prenda.CategoriaPrendaId);
                return View(prenda);
            }

            prenda.Nombre = prenda.Nombre.Trim();
            prenda.Descripcion = string.IsNullOrWhiteSpace(prenda.Descripcion) ? null : prenda.Descripcion.Trim();

            _context.Add(prenda);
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

            var prenda = await _context.Prendas.FindAsync(id);
            if (prenda == null)
            {
                return NotFound();
            }

            await CargarCategoriasAsync(prenda.CategoriaPrendaId);
            return View(prenda);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> Edit(int id, Prenda prenda)
        {
            if (id != prenda.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await CargarCategoriasAsync(prenda.CategoriaPrendaId);
                return View(prenda);
            }

            var existente = await _context.Prendas.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Nombre = prenda.Nombre.Trim();
            existente.Descripcion = string.IsNullOrWhiteSpace(prenda.Descripcion) ? null : prenda.Descripcion.Trim();
            existente.CategoriaPrendaId = prenda.CategoriaPrendaId;
            existente.PrecioBase = prenda.PrecioBase;
            existente.Activo = prenda.Activo;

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

            var prenda = await _context.Prendas
                .Include(p => p.CategoriaPrenda)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prenda == null)
            {
                return NotFound();
            }

            return View(prenda);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var prenda = await _context.Prendas.FindAsync(id);
            if (prenda != null)
            {
                _context.Prendas.Remove(prenda);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
