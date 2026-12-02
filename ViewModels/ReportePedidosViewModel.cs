using Microsoft.AspNetCore.Mvc.Rendering;

namespace ConfeccionesYarely.ViewModels
{
    public class ReportePedidosViewModel
    {
        // FILTROS

        public DateTime? FechaDesde { get; set; }

        public DateTime? FechaHasta { get; set; }

        public int? ClienteId { get; set; }

        public string? Estado { get; set; }

        public List<SelectListItem> Clientes { get; set; } = new();

        public List<SelectListItem> Estados { get; set; } = new();

        // RESULTADOS

        public List<ReportePedidoItemViewModel> Pedidos { get; set; } = new();

        public int TotalPedidos => Pedidos.Count;

        public int PedidosEntregados =>
            Pedidos.Count(p => p.Estado == "Entregado");

        public int PedidosCancelados =>
            Pedidos.Count(p => p.Estado == "Cancelado");

        public int PedidosPendientes =>
            Pedidos.Count(p => p.Estado != "Entregado" &&
                               p.Estado != "Cancelado");

        public int TotalPrendas =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.PrendasSolicitadas);

        public int TotalPrendasEntregadas =>
            Pedidos.Sum(p => p.PrendasEntregadas);

        public decimal ImporteTotal =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.Total);

        public decimal TotalPagado =>
            Pedidos.Sum(p => p.TotalPagado);

        public decimal SaldoPendiente =>
            Pedidos.Where(p => p.Estado != "Cancelado")
                   .Sum(p => p.SaldoPendiente);
    }

    public class ReportePedidoItemViewModel
    {
        public int Id { get; set; }

        public string Cliente { get; set; } = string.Empty;

        public DateTime FechaRegistro { get; set; }

        public DateTime FechaEntrega { get; set; }

        public string Estado { get; set; } = string.Empty;

        public int PrendasSolicitadas { get; set; }

        public int PrendasEntregadas { get; set; }

        public int PrendasPendientes =>
            Math.Max(0, PrendasSolicitadas - PrendasEntregadas);

        public decimal Total { get; set; }

        public decimal TotalPagado { get; set; }

        public decimal SaldoPendiente =>
            Math.Max(0m, Total - TotalPagado);
    }
}