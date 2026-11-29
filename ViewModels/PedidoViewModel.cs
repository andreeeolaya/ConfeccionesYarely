using System.ComponentModel.DataAnnotations;
using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.ViewModels
{
    public class PedidoViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un cliente.")]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        [Display(Name = "Fecha de pedido")]
        public DateTime FechaPedido { get; set; } = DateTime.Today;

        [Display(Name = "Fecha de entrega estimada")]
        public DateTime? FechaEntregaEstimada { get; set; }

        [StringLength(40)]
        public string Estado { get; set; } = EstadosPedido.Recibido;

        [StringLength(300)]
        [Display(Name = "Observaciones")]
        public string? Observaciones { get; set; }

        [Range(0, 99999999, ErrorMessage = "El anticipo no puede ser negativo.")]
        [Display(Name = "Anticipo inicial")]
        public decimal AnticipoInicial { get; set; }

        public decimal Subtotal { get; set; }
        public decimal Total { get; set; }
        public decimal SaldoPendiente { get; set; }

        public List<DetallePedido> Detalles { get; set; } = new();
    }
}
