using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ConfeccionesYarely.Controllers;
[Authorize(Roles = "Administrador,RecepcionVentas")]
public class EntregasController(YarelyDbContext db, IEntregaService entregas, ILogger<EntregasController> logger) : Controller
{
    public async Task<IActionResult> Index(int pedidoId)
    {
        var pedido = await db.Pedidos.AsNoTracking().Include(p => p.Cliente).Include(p => p.Detalles).ThenInclude(d => d.Prenda)
            .Include(p => p.Detalles).ThenInclude(d => d.Talla).Include(p => p.Detalles).ThenInclude(d => d.Color)
            .SingleOrDefaultAsync(p => p.Id == pedidoId);
        if (pedido == null) return NotFound();
        var historial = await db.Entregas.AsNoTracking().Include(e => e.Responsable).Include(e => e.Detalles)
            .Where(e => e.PedidoId == pedidoId).OrderByDescending(e => e.FechaEntrega).ToListAsync();
        return View(new EntregaViewModel { PedidoId = pedidoId, Pedido = pedido, Historial = historial,
            Lineas = pedido.Detalles.Select(d => new LineaEntregaViewModel { DetallePedidoId = d.Id,
                Descripcion = $"{d.Prenda?.Nombre} / {d.Talla?.Codigo} / {d.Color?.Nombre}",
                Pendiente = d.Cantidad - historial.SelectMany(e => e.Detalles).Where(e => e.DetallePedidoId == d.Id).Sum(e => e.Cantidad) }).ToList() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(EntregaViewModel modelo)
    {
        if (!ModelState.IsValid) TempData["Error"] = "Revise los campos de la entrega.";
        else await Ejecutar(() => entregas.RegistrarAsync(modelo, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));
        return RedirectToAction(nameof(Index), new { pedidoId = modelo.PedidoId });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cerrar(int pedidoId)
    {
        await Ejecutar(() => entregas.CerrarAsync(pedidoId));
        return RedirectToAction(nameof(Index), new { pedidoId });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarConformidad(int id, int pedidoId)
    {
        await Ejecutar(() => entregas.ConfirmarConformidadAsync(id, pedidoId));
        return RedirectToAction(nameof(Index), new { pedidoId });
    }
    private async Task Ejecutar(Func<Task> operacion)
    {
        try { await operacion(); TempData["Exito"] = "Operación registrada."; }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch (DbUpdateException ex) { logger.LogError(ex, "No se pudo guardar la entrega"); TempData["Error"] = "No se guardó la operación. Actualice y revise el historial antes de reintentar."; }
    }
}
