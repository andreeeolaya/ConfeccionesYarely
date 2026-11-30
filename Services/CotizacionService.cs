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

            return Math.Round(detalle.Cantidad * detalle.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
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

            pedido.Total = Math.Round(sumaDetalles, 2, MidpointRounding.AwayFromZero);

            if (pagos != null)
            {
                decimal totalPagado = Math.Round(pagos.Where(p => !p.Anulado).Sum(p => p.Monto), 2, MidpointRounding.AwayFromZero);
                pedido.Adelanto = totalPagado > pedido.Total ? pedido.Total : totalPagado;
            }
            else if (pedido.Adelanto > pedido.Total)
            {
                pedido.Adelanto = pedido.Total;
            }
        }

        public decimal CalcularSaldoPendiente(decimal total, IEnumerable<Pago>? pagos = null)
        {
            decimal totalPagado = pagos?.Where(p => !p.Anulado).Sum(p => p.Monto) ?? 0m;
            decimal saldo = total - totalPagado;
            return saldo > 0m ? Math.Round(saldo, 2, MidpointRounding.AwayFromZero) : 0m;
        }
    }
}

