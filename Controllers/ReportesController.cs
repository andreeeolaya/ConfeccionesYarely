using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ConfeccionesYarely.Controllers;
[Authorize(Roles = "Administrador,RecepcionVentas")]
public class ReportesController(ReporteService reportes) : Controller
{
    public async Task<IActionResult> Index(ReporteViewModel modelo)
    {
        if (ModelState.IsValid) {
            try { await reportes.GenerarAsync(modelo); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        return View(modelo);
    }
}
