using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.Services
{
    public interface ICotizacionService
    {
        decimal CalcularSubtotalDetalle(DetallePedido detalle);
        void RecalcularTotalesPedido(Pedido pedido, IEnumerable<Pago>? pagos = null);
        decimal CalcularSaldoPendiente(decimal total, IEnumerable<Pago>? pagos = null);
    }
}
