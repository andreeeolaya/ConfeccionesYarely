using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class ProveedoresController : Controller
{
    private readonly YarelyDbContext _db;

    public ProveedoresController(YarelyDbContext db)
    {
        _db = db;
    }

    
    public async Task<IActionResult> Index()
    {
        var proveedores = await _db.Proveedores
            .OrderBy(p => p.Nombre)
            .AsNoTracking()
            .ToListAsync();

        return View(proveedores);
    }

    
    public IActionResult Crear()
    {
        return View(new Proveedor());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Proveedor proveedor)
    {
        if (!ModelState.IsValid)
            return View(proveedor);

        if (!string.IsNullOrWhiteSpace(proveedor.Ruc))
        {
            bool existe = await _db.Proveedores
                .AnyAsync(p => p.Ruc == proveedor.Ruc);

            if (existe)
            {
                ModelState.AddModelError(
                    "Ruc",
                    "RUC ya registrado.");

                return View(proveedor);
            }
        }

        proveedor.Nombre = proveedor.Nombre.Trim();

        _db.Proveedores.Add(proveedor);

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    
    public async Task<IActionResult> Editar(int id)
    {
        var proveedor = await _db.Proveedores
            .FindAsync(id);

        if (proveedor == null)
            return NotFound();

        return View(proveedor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        Proveedor proveedor)
    {
        if (id != proveedor.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(proveedor);

        var actual = await _db.Proveedores
            .FindAsync(id);

        if (actual == null)
            return NotFound();

        actual.Nombre = proveedor.Nombre.Trim();
        actual.Ruc = proveedor.Ruc;
        actual.Contacto = proveedor.Contacto;
        actual.Telefono = proveedor.Telefono;
        actual.Correo = proveedor.Correo;
        actual.Direccion = proveedor.Direccion;
        actual.Activo = proveedor.Activo;

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var proveedor = await _db.Proveedores
            .FindAsync(id);

        if (proveedor != null)
        {
            proveedor.Activo = false;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
