using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class EtapasProduccionController : Controller
{
    private readonly YarelyDbContext _db;

    public EtapasProduccionController(
        YarelyDbContext db)
    {
        _db = db;
    }

   
    public async Task<IActionResult> Index()
    {
        var etapas = await _db.EtapasProduccion
            .OrderBy(e => e.Orden)
            .AsNoTracking()
            .ToListAsync();

        return View(etapas);
    }

   
    public IActionResult Crear()
    {
        return View(new EtapaProduccion());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        EtapaProduccion etapa)
    {
        if (!ModelState.IsValid)
            return View(etapa);

        bool existe = await _db.EtapasProduccion
            .AnyAsync(e =>
                e.Nombre == etapa.Nombre ||
                e.Orden == etapa.Orden);

        if (existe)
        {
            ModelState.AddModelError(
                "",
                "Nombre u orden ya utilizados.");

            return View(etapa);
        }

        etapa.Nombre = etapa.Nombre.Trim();

        _db.EtapasProduccion.Add(etapa);

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    
    public async Task<IActionResult> Editar(int id)
    {
        var etapa = await _db.EtapasProduccion
            .FindAsync(id);

        if (etapa == null)
            return NotFound();

        return View(etapa);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        EtapaProduccion etapa)
    {
        if (id != etapa.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(etapa);

        bool duplicado = await _db.EtapasProduccion
            .AnyAsync(e =>
                e.Id != id &&
                (e.Nombre == etapa.Nombre ||
                 e.Orden == etapa.Orden));

        if (duplicado)
        {
            ModelState.AddModelError(
                "",
                "Nombre u orden ya utilizados.");

            return View(etapa);
        }

        var actual = await _db.EtapasProduccion
            .FindAsync(id);

        if (actual == null)
            return NotFound();

        actual.Nombre = etapa.Nombre.Trim();
        actual.Descripcion = etapa.Descripcion;
        actual.Orden = etapa.Orden;
        actual.Activa = etapa.Activa;

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
