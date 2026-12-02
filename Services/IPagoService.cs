using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.Services
{
    public interface IPagoService
    {
        Task<(bool Exito, string Mensaje)> RegistrarPagoAsync(
            int pedidoId,
            decimal monto,
            string tipoPago,
            string metodo,
            int registradoPorId,
            string? numeroReferencia = null,
            string? observacion = null);

        Task<List<Pago>> ObtenerPagosPorPedidoAsync(int pedidoId);

        Task<decimal> CalcularSaldoPendienteAsync(int pedidoId);

        Task<(bool Exito, string Mensaje)> EliminarPagoAsync(
            int id,
            int pedidoId,
            int usuarioId);
    }
}
