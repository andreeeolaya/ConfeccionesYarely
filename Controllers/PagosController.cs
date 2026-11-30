using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,RecepcionVentas")]
public class PagosController(IPagoService pagos, ILogger<PagosController> logger) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarAnticipo(int pedidoId, decimal monto, string metodo = "Efectivo", string? observacion = null, string tipo = "Adelanto")
    {
        if (!ModelState.IsValid) TempData["ErrorPago"] = "Revise los datos del pago.";
        else await Ejecutar(() => pagos.RegistrarAsync(pedidoId, monto, metodo, tipo, observacion, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));
        return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> EliminarPago(int id, int pedidoId, string motivo = "")
    {
        await Ejecutar(() => pagos.AnularAsync(id, pedidoId, motivo, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));
        return RedirectToAction("Details", "Pedidos", new { id = pedidoId });
    }

    private async Task Ejecutar(Func<Task> operacion)
    {
        try { await operacion(); }
        catch (InvalidOperationException ex) { TempData["ErrorPago"] = ex.Message; }
        catch (DbUpdateException ex) { logger.LogError(ex, "No se pudo guardar el pago"); TempData["ErrorPago"] = "No se guardó el pago. Actualice la página y revise el historial antes de reintentar."; }
    }
}
