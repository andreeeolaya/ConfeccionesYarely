using System.Security.Claims;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador,RecepcionVentas")]
    public class PagosController : Controller
    {
        private readonly IPagoService _pagoService;

        public PagosController(IPagoService pagoService)
        {
            _pagoService = pagoService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarPago(
            int pedidoId,
            decimal monto,
            string tipoPago = "Anticipo",
            string metodo = "Efectivo",
            string? numeroReferencia = null,
            string? observacion = null)
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(usuarioId, out int registradoPorId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorPago"] =
                    "Los datos del pago no son válidos.";

                return RedirectToAction(
                    "Details", "Pedidos", new { id = pedidoId });
            }

            var resultado = await _pagoService.RegistrarPagoAsync(
                pedidoId,
                monto,
                tipoPago,
                metodo,
                registradoPorId,
                numeroReferencia,
                observacion);

            if (resultado.Exito)
            {
                TempData["ExitoPago"] = resultado.Mensaje;
            }
            else
            {
                TempData["ErrorPago"] = resultado.Mensaje;
            }

            return RedirectToAction(
                "Details", "Pedidos", new { id = pedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarPago(
            int id,
            int pedidoId)
        {
            var usuarioSesion = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(usuarioSesion, out int usuarioId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorPago"] =
                    "Los datos proporcionados no son válidos.";

                return RedirectToAction(
                    "Details", "Pedidos", new { id = pedidoId });
            }

            var resultado = await _pagoService.EliminarPagoAsync(
                id,
                pedidoId,
                usuarioId);

            if (resultado.Exito)
            {
                TempData["ExitoPago"] = resultado.Mensaje;
            }
            else
            {
                TempData["ErrorPago"] = resultado.Mensaje;
            }

            return RedirectToAction(
                "Details", "Pedidos", new { id = pedidoId });
        }
    }
}
