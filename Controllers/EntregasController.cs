using System.Security.Claims;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador,RecepcionVentas")]
    public class EntregasController : Controller
    {
        private readonly IEntregaService _entregaService;

        public EntregasController(IEntregaService entregaService)
        {
            _entregaService = entregaService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarEntrega(
            int pedidoId,
            int detallePedidoId,
            int cantidadEntregada,
            string recibidoPor,
            bool conformidadCliente,
            string? observaciones = null)
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(usuarioId, out int responsableId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorEntrega"] =
                    "Los datos de la entrega no son válidos.";

                return RedirectToAction(
                    "Details",
                    "Pedidos",
                    new { id = pedidoId });
            }

            var resultado = await _entregaService.RegistrarEntregaAsync(
                pedidoId,
                detallePedidoId,
                cantidadEntregada,
                responsableId,
                recibidoPor,
                conformidadCliente,
                observaciones);

            if (resultado.Exito)
            {
                TempData["ExitoEntrega"] = resultado.Mensaje;
            }
            else
            {
                TempData["ErrorEntrega"] = resultado.Mensaje;
            }

            return RedirectToAction(
                "Details",
                "Pedidos",
                new { id = pedidoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarConformidad(
            int entregaId,
            int pedidoId)
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(usuarioId, out int responsableId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorEntrega"] =
                    "Los datos de la conformidad no son válidos.";

                return RedirectToAction(
                    "Details",
                    "Pedidos",
                    new { id = pedidoId });
            }

            var resultado =
                await _entregaService.ConfirmarConformidadAsync(
                    entregaId,
                    pedidoId,
                    responsableId);

            if (resultado.Exito)
            {
                TempData["ExitoEntrega"] = resultado.Mensaje;
            }
            else
            {
                TempData["ErrorEntrega"] = resultado.Mensaje;
            }

            return RedirectToAction(
                "Details",
                "Pedidos",
                new { id = pedidoId });
        }
    }
}