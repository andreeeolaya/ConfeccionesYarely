using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion,Operario")]
public class ProduccionController : Controller
{
    private readonly YarelyDbContext _db;
    private readonly IProduccionService _service;

    public ProduccionController(
        YarelyDbContext db,
        IProduccionService service)
    {
        _db = db;
        _service = service;
    }

    
    [Authorize(Roles = "Administrador,Produccion")]
    public async Task<IActionResult> Index()
    {
        var ordenes = await _db.OrdenesProduccion
            .Include(o => o.Pedido)
            .Include(o => o.Responsable)
            .OrderByDescending(o => o.FechaCreacion)
            .AsNoTracking()
            .ToListAsync();

        return View(ordenes);
    }

  
    [Authorize(Roles = "Administrador,Produccion")]
    public async Task<IActionResult> Crear()
    {
        ViewBag.Pedidos = new SelectList(
            await _db.Pedidos
                .Where(p => p.Estado == "Confirmado")
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Id");

        ViewBag.Responsables = new SelectList(
            await _db.Usuarios
                .Where(u => u.Estado)
                .AsNoTracking()
                .ToListAsync(),
            "IdUsuario",
            "NombreCompleto");

        return View();
    }

    [Authorize(Roles = "Administrador,Produccion")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        int pedidoId,
        int? responsableId,
        string? observaciones)
    {
        try
        {
            var orden = await _service.CrearOrdenAsync(
                pedidoId,
                responsableId,
                observaciones);

            TempData["Ok"] =
                $"Orden #{orden.Id} creada correctamente.";

            return RedirectToAction(
                nameof(Detalle),
                new { id = orden.Id });
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;

            return RedirectToAction(nameof(Crear));
        }
    }

    
    public async Task<IActionResult> Detalle(int id)
    {
        var orden = await _db.OrdenesProduccion
            .Include(o => o.Pedido)
                .ThenInclude(p => p!.Detalles)
            .Include(o => o.Responsable)
            .Include(o => o.Avances)
                .ThenInclude(a => a.EtapaProduccion)
            .Include(o => o.Avances)
                .ThenInclude(a => a.Operario)
            .Include(o => o.ControlesCalidad)
                .ThenInclude(c => c.Inspector)
            .Include(o => o.Consumos)
                .ThenInclude(c => c.Material)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (orden == null)
            return NotFound();

        ViewBag.Operarios = new SelectList(
            await _db.Usuarios
                .Include(u => u.Rol)
                .Where(u =>
                    u.Estado &&
                    u.Rol!.Nombre == "Operario")
                .AsNoTracking()
                .ToListAsync(),
            "IdUsuario",
            "NombreCompleto");

        ViewBag.Etapas = new SelectList(
            await _db.EtapasProduccion
                .Where(e => e.Activa)
                .OrderBy(e => e.Orden)
                .AsNoTracking()
                .ToListAsync(),
            "Id",
            "Nombre");

        return View(orden);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Avance(
        int ordenId,
        int etapaId,
        int operarioId,
        int porcentaje,
        string estado,
        string? observaciones)
    {
        try
        {
            
            if (User.IsInRole("Operario"))
            {
                var uid = int.Parse(
                    User.FindFirst(
                        ClaimTypes.NameIdentifier)!.Value);

                if (uid != operarioId)
                {
                    throw new InvalidOperationException(
                        "Solo puedes registrar avances a tu nombre.");
                }

                bool asignado =
                    await _db.AvancesProduccion.AnyAsync(a =>
                        a.OrdenProduccionId == ordenId &&
                        a.EtapaProduccionId == etapaId &&
                        (a.OperarioId == null ||
                         a.OperarioId == uid));

                if (!asignado)
                {
                    throw new InvalidOperationException(
                        "Esta tarea no está asignada a tu usuario.");
                }
            }

            await _service.RegistrarAvanceAsync(
                ordenId,
                etapaId,
                operarioId,
                porcentaje,
                estado,
                observaciones);

            TempData["Ok"] = "Avance actualizado.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(
            nameof(Detalle),
            new { id = ordenId });
    }

   
    [Authorize(Roles = "Administrador,Produccion")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Calidad(
        int ordenId,
        int inspectorId,
        string resultado,
        string observaciones,
        string? correcciones)
    {
        try
        {
            await _service.RegistrarControlCalidadAsync(
                ordenId,
                inspectorId,
                resultado,
                observaciones,
                correcciones);

            TempData["Ok"] =
                "Control de calidad registrado.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(
            nameof(Detalle),
            new { id = ordenId });
    }

    
    public async Task<IActionResult> Tareas()
    {
        var uid = int.Parse(
            User.FindFirst(
                ClaimTypes.NameIdentifier)!.Value);

        var tareas = await _db.AvancesProduccion
            .Include(a => a.OrdenProduccion)
                .ThenInclude(o => o!.Pedido)
            .Include(a => a.EtapaProduccion)
            .Where(a => a.OperarioId == uid)
            .AsNoTracking()
            .ToListAsync();

        return View(tareas);
    }
}