using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class ComprasController : Controller
{
    private readonly YarelyDbContext _db;
    private readonly IInventarioService _service;

    public ComprasController(
        YarelyDbContext db,
        IInventarioService service)
    {
        _db = db;
        _service = service;
    }

   
    public async Task<IActionResult> Index()
    {
        var compras = await _db.Compras
            .Include(c => c.Proveedor)
            .OrderByDescending(c => c.FechaCompra)
            .AsNoTracking()
            .ToListAsync();

        return View(compras);
    }

    
    public async Task<IActionResult> Crear()
    {
        await CargarListas();

        var vm = new CompraCreateViewModel();

        vm.Lineas.Add(new CompraLineaViewModel());

        return View(vm);
    }

    private async Task CargarListas()
    {
        ViewBag.Proveedores = new SelectList(
            await _db.Proveedores
                .Where(p => p.Activo)
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Nombre");

        ViewBag.MaterialesLista = await _db.Materiales
            .Where(m => m.Activo)
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .ToListAsync();
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        CompraCreateViewModel vm)
    {
        vm.Lineas = vm.Lineas
            .Where(l =>
                l.MaterialId > 0 ||
                l.Cantidad > 0 ||
                l.PrecioUnitario > 0)
            .ToList();

        if (!ModelState.IsValid ||
            vm.Lineas.Count == 0 ||
            vm.Lineas.Any(l =>
                l.MaterialId <= 0 ||
                l.Cantidad <= 0 ||
                l.PrecioUnitario <= 0))
        {
            ModelState.AddModelError(
                "",
                "Cada línea debe seleccionar material y tener cantidad y precio mayores a cero.");

            await CargarListas();

            return View(vm);
        }

        try
        {
            var lineas = vm.Lineas
                .Select(l => new LineaCompraInput(
                    l.MaterialId,
                    l.Cantidad,
                    l.PrecioUnitario))
                .ToList();

            await _service.RegistrarCompraAsync(
                vm.ProveedorId,
                lineas,
                vm.Observaciones);

            TempData["Ok"] =
                "Compra registrada y stock actualizado.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);

            await CargarListas();

            return View(vm);
        }
    }

    
    public async Task<IActionResult> Detalle(int id)
    {
        var compra = await _db.Compras
            .Include(c => c.Proveedor)
            .Include(c => c.Detalles)
                .ThenInclude(d => d.Material)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null)
            return NotFound();

        return View(compra);
    }
}
