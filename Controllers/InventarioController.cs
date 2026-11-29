using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class InventarioController : Controller
{
    private readonly YarelyDbContext _db;
    private readonly IInventarioService _service;

    public InventarioController(
        YarelyDbContext db,
        IInventarioService service)
    {
        _db = db;
        _service = service;
    }

    
    public async Task<IActionResult> Index()
    {
        var materiales = await _db.Materiales
            .OrderBy(m => m.Nombre)
            .AsNoTracking()
            .ToListAsync();

        return View(materiales);
    }

    
    public async Task<IActionResult> Kardex(
        int? materialId)
    {
        var consulta = _db.MovimientosInventario
            .Include(m => m.Material)
            .Include(m => m.Compra)
            .Include(m => m.OrdenProduccion)
            .AsNoTracking();

        if (materialId.HasValue)
        {
            consulta = consulta.Where(
                m => m.MaterialId == materialId);
        }

        ViewBag.Materiales = new SelectList(
            await _db.Materiales
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Nombre",
            materialId);

        var movimientos = await consulta
            .OrderByDescending(m => m.Fecha)
            .ToListAsync();

        return View(movimientos);
    }

    
    public async Task<IActionResult> Movimiento()
    {
        ViewBag.Materiales = new SelectList(
            await _db.Materiales
                .Where(m => m.Activo)
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Nombre");

        return View();
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Movimiento(
        int materialId,
        decimal cantidad,
        string tipo,
        string motivo)
    {
        try
        {
            await _service.AjustarStockAsync(
                materialId,
                cantidad,
                tipo,
                motivo);

            TempData["Ok"] = "Movimiento aplicado.";

            return RedirectToAction(
                nameof(Kardex),
                new { materialId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;

            return RedirectToAction(nameof(Movimiento));
        }
    }

    
    public async Task<IActionResult> Consumo()
    {
        ViewBag.Ordenes = new SelectList(
            await _db.OrdenesProduccion
                .Where(o => o.Estado != "Cancelada")
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Id");

        ViewBag.Materiales = new SelectList(
            await _db.Materiales
                .Where(m => m.Activo)
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Nombre");

        return View();
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Consumo(
        int ordenId,
        int materialId,
        decimal cantidad,
        string? observaciones)
    {
        try
        {
            await _service.RegistrarConsumoAsync(
                ordenId,
                materialId,
                cantidad,
                observaciones);

            TempData["Ok"] =
                "Consumo registrado y stock descontado.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(
            nameof(Kardex),
            new { materialId });
    }

    
    public async Task<IActionResult> StockMinimo()
    {
        var materiales = await _db.Materiales
            .Where(m =>
                m.Activo &&
                m.StockActual <= m.StockMinimo)
            .OrderBy(m => m.Nombre)
            .AsNoTracking()
            .ToListAsync();

        return View(materiales);
    }
}
