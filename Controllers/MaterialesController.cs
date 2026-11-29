using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class MaterialesController : Controller
{
    private readonly YarelyDbContext _db;

    public MaterialesController(YarelyDbContext db)
    {
        _db = db;
    }

    
    public async Task<IActionResult> Index(
        string? buscar)
    {
        var consulta = _db.Materiales.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            consulta = consulta.Where(m =>
                m.Nombre.Contains(buscar) ||
                m.Codigo.Contains(buscar));
        }

        return View(await consulta
            .OrderBy(m => m.Nombre)
            .AsNoTracking()
            .ToListAsync());
    }

    
    public IActionResult Crear()
    {
        return View(new Material());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Material material)
    {
        if (!ModelState.IsValid)
            return View(material);

        material.Codigo = material.Codigo.Trim();
        material.Nombre = material.Nombre.Trim();

        bool existe = await _db.Materiales
            .AnyAsync(m => m.Codigo == material.Codigo);

        if (existe)
        {
            ModelState.AddModelError(
                "Codigo",
                "Código ya registrado.");

            return View(material);
        }

        material.StockActual = 0;

        _db.Materiales.Add(material);

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

   
    public async Task<IActionResult> Editar(int id)
    {
        var material = await _db.Materiales
            .FindAsync(id);

        if (material == null)
            return NotFound();

        return View(material);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        Material material)
    {
        if (id != material.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(material);

        var actual = await _db.Materiales
            .FindAsync(id);

        if (actual == null)
            return NotFound();

        actual.Codigo = material.Codigo.Trim();
        actual.Nombre = material.Nombre.Trim();
        actual.UnidadMedida = material.UnidadMedida;
        actual.StockMinimo = material.StockMinimo;
        actual.CostoUnitario = material.CostoUnitario;
        actual.Activo = material.Activo;

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var material = await _db.Materiales
            .FindAsync(id);

        if (material != null)
        {
            material.Activo = false;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
