using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private readonly YarelyDbContext _context;

        public ClientesController(YarelyDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Clientes.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();
                query = query.Where(c =>
                    c.Nombre.Contains(filtro) ||
                    c.Documento.Contains(filtro) ||
                    (c.Contacto != null && c.Contacto.Contains(filtro)));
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

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public IActionResult Create()
        {
            return View(new Cliente { Activo = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Create(Cliente cliente)
        {
            if (!ModelState.IsValid)
            {
                return View(cliente);
            }

            cliente.Tipo = cliente.Tipo.Trim();
            cliente.Nombre = cliente.Nombre.Trim();
            cliente.Documento = cliente.Documento.Trim();
            cliente.Contacto = string.IsNullOrWhiteSpace(cliente.Contacto) ? null : cliente.Contacto.Trim();

            _context.Add(cliente);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Edit(int id, Cliente cliente)
        {
            if (id != cliente.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(cliente);
            }

            var existente = await _context.Clientes.FindAsync(id);
            if (existente == null)
            {
                return NotFound();
            }

            existente.Tipo = cliente.Tipo.Trim();
            existente.Nombre = cliente.Nombre.Trim();
            existente.Documento = cliente.Documento.Trim();
            existente.Contacto = string.IsNullOrWhiteSpace(cliente.Contacto) ? null : cliente.Contacto.Trim();
            existente.Activo = cliente.Activo;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
