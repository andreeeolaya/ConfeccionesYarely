using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.Services
{
    public class CotizacionService : ICotizacionService
    {
        public decimal CalcularSubtotalDetalle(DetallePedido detalle)
        {
            if (detalle == null || detalle.Cantidad <= 0 || detalle.PrecioUnitario < 0)
            {
                return 0m;
            }

            return Math.Round(
                detalle.Cantidad * detalle.PrecioUnitario,
                2,
                MidpointRounding.AwayFromZero);
        }

        public void RecalcularTotalesPedido(Pedido pedido, IEnumerable<Pago>? pagos = null)
        {
            if (pedido == null)
            {
                return;
            }

            decimal sumaDetalles = 0m;

            if (pedido.Detalles != null)
            {
                foreach (var item in pedido.Detalles)
                {
                    item.Subtotal = CalcularSubtotalDetalle(item);
                    sumaDetalles += item.Subtotal;
                }
            }

            pedido.Total = Math.Round(
                sumaDetalles,
                2,
                MidpointRounding.AwayFromZero);

            if (pagos != null)
            {
                pedido.Adelanto = Math.Round(
                    pagos.Sum(p => p.Monto),
                    2,
                    MidpointRounding.AwayFromZero);
            }
        }

        public decimal CalcularSaldoPendiente(decimal total, IEnumerable<Pago>? pagos = null)
        {
            decimal totalPagado = Math.Round(
                pagos?.Sum(p => p.Monto) ?? 0m,
                2,
                MidpointRounding.AwayFromZero);

            decimal saldo = Math.Round(
                total - totalPagado,
                2,
                MidpointRounding.AwayFromZero);

            return Math.Max(0m, saldo);
        }
    }
}