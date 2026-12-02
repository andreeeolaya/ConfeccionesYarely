using Microsoft.AspNetCore.Mvc.Rendering;
namespace ConfeccionesYarely.ViewModels
{
    public class ReportePagosViewModel
    {
        public List<ReportePagoItemViewModel> Pagos { get; set; } = new();

        // FILTROS DE PAGOS

        public DateTime? FechaDesde { get; set; }

        public DateTime? FechaHasta { get; set; }

        public int? ClienteId { get; set; }

        public string? TipoPago { get; set; }

        public string? Metodo { get; set; }

        public List<SelectListItem> Clientes { get; set; } = new();

        public List<SelectListItem> TiposPago { get; set; } = new();

        public List<SelectListItem> MetodosPago { get; set; } = new();

        public bool TieneFiltros =>
            FechaDesde.HasValue ||
            FechaHasta.HasValue ||
            ClienteId.HasValue ||
            !string.IsNullOrWhiteSpace(TipoPago) ||
            !string.IsNullOrWhiteSpace(Metodo);

        public decimal TotalRecaudadoAcumulado =>
            Pedidos.Sum(p => p.TotalPagado);

        public int PagosInconsistentesAcumulados { get; set; }

        public List<ReporteSaldoPedidoViewModel> Pedidos { get; set; } = new();

        public int TotalPagos => Pagos.Count;

        public int TotalPedidos => Pedidos.Count;

        public decimal TotalRecaudado =>
            Pagos.Sum(p => p.Monto);

        public decimal TotalAnticipos =>
            Pagos.Where(p => p.TipoPago == "Anticipo")
                 .Sum(p => p.Monto);

        public decimal TotalAbonos =>
            Pagos.Where(p => p.TipoPago == "Abono")
                 .Sum(p => p.Monto);

        public decimal TotalPagosFinales =>
            Pagos.Where(p => p.TipoPago == "Pago final")
                 .Sum(p => p.Monto);

        public int CantidadAnticipos =>
            Pagos.Count(p => p.TipoPago == "Anticipo");

        public int CantidadAbonos =>
            Pagos.Count(p => p.TipoPago == "Abono");

        public int CantidadPagosFinales =>
            Pagos.Count(p => p.TipoPago == "Pago final");

        public decimal ImporteTotalPedidos =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.Total);

        public decimal TotalPagadoPedidosVigentes =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.TotalPagado);

        public decimal SaldoTotalPendiente =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.SaldoPendiente);

        public decimal PagosPedidosCancelados =>
            Pedidos.Where(p => p.Estado == "Cancelado")
                   .Sum(p => p.TotalPagado);

        public int PedidosPagados =>
            Pedidos.Count(p =>
                p.Estado != "Cancelado" &&
                p.Total > 0 &&
                p.TotalPagado == p.Total);

        public int PedidosConSaldo =>
            Pedidos.Count(p =>
                p.Estado != "Cancelado" &&
                p.SaldoPendiente > 0);

        public int PedidosSinImporte =>
            Pedidos.Count(p =>
                p.Estado != "Cancelado" &&
                p.Total == 0);

        public int PedidosConsistentes =>
            Pedidos.Count(p => p.EsConsistente);

        public int PedidosInconsistentes =>
            Pedidos.Count(p => !p.EsConsistente);

        public int PagosInconsistentes =>
            Pagos.Count(p => !p.EsConsistente);

        public decimal PorcentajeRecaudacion =>
            ImporteTotalPedidos == 0
                ? 0
                : TotalPagadoPedidosVigentes /
                  ImporteTotalPedidos * 100m;
    }

    public class ReportePagoItemViewModel
    {
        public int Id { get; set; }

        public int PedidoId { get; set; }

        public string Cliente { get; set; } = string.Empty;

        public DateTime FechaPago { get; set; }

        public string TipoPago { get; set; } = string.Empty;

        public string Metodo { get; set; } = string.Empty;

        public decimal Monto { get; set; }

        public string? NumeroReferencia { get; set; }

        public int? RegistradoPorId { get; set; }

        public string Responsable { get; set; } = string.Empty;

        public string? Observacion { get; set; }

        public bool EsConsistente =>
            Monto > 0 &&
            Monto <= 99999999m &&
            Monto == Math.Round(
                Monto, 2, MidpointRounding.AwayFromZero) &&
            (TipoPago == "Anticipo" ||
             TipoPago == "Abono" ||
             TipoPago == "Pago final") &&
            (Metodo == "Efectivo" ||
             Metodo == "Yape / Plin" ||
             Metodo == "Transferencia" ||
             Metodo == "Tarjeta");
    }

    public class ReporteSaldoPedidoViewModel
    {
        public int Id { get; set; }

        public string Cliente { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public decimal Total { get; set; }

        public decimal TotalDetalles { get; set; }

        public decimal AdelantoRegistrado { get; set; }

        public decimal TotalPagado { get; set; }

        public int NumeroPagos { get; set; }

        public decimal SaldoPendiente =>
            Math.Max(0m, Total - TotalPagado);

        public decimal ExcesoPago =>
            Math.Max(0m, TotalPagado - Total);

        public bool EsConsistente =>
            Total >= 0 &&
            Total == TotalDetalles &&
            TotalPagado >= 0 &&
            TotalPagado <= Total &&
            AdelantoRegistrado == TotalPagado &&
            (Estado != "Entregado" ||
             (Total > 0 && TotalPagado == Total));

        public string EstadoPago
        {
            get
            {
                if (!EsConsistente)
                    return "Revisar";

                if (Estado == "Cancelado")
                    return "Cancelado";

                if (Total == 0)
                    return "Sin importe";

                if (TotalPagado == Total)
                    return "Pagado";

                if (TotalPagado == 0)
                    return "Sin pagos";

                return "Pago parcial";
            }
        }
    }
}