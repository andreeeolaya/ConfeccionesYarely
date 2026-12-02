using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.Services
{
    public interface IEntregaService
    {
        Task<(bool Exito, string Mensaje)> RegistrarEntregaAsync(
            int pedidoId,
            int detallePedidoId,
            int cantidadEntregada,
            int responsableId,
            string recibidoPor,
            bool conformidadCliente,
            string? observaciones = null);

        Task<List<Entrega>> ObtenerEntregasPorPedidoAsync(
            int pedidoId);

        Task<int> CalcularCantidadEntregadaAsync(
            int detallePedidoId);

        Task<int> CalcularCantidadPendienteAsync(
            int detallePedidoId);

        Task<bool> PedidoCompletamenteEntregadoAsync(
            int pedidoId);

        Task<(bool Exito, string Mensaje)> ConfirmarConformidadAsync(
            int entregaId,
            int pedidoId,
            int usuarioId);

        Task<bool> TodasLasEntregasConformesAsync(
            int pedidoId);
    }
}