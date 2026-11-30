using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Pedido
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        public Cliente? Cliente { get; set; }

        [Display(Name = "Fecha de registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de entrega")]
        public DateTime FechaEntrega { get; set; }

        [Required]
        [StringLength(40)]
        public string Estado { get; set; } = "Recibido";

        [Range(0, 99999999)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        [Range(0, 99999999)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Adelanto { get; set; }

        [StringLength(300)]
        public string? Observaciones { get; set; }

        [Display(Name = "Fecha de cotización")]
        public DateTime? FechaCotizacion { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Vencimiento de cotización")]
        public DateTime? FechaVencimientoCotizacion { get; set; }

        [Display(Name = "Cotización aceptada")]
        public bool? CotizacionAceptada { get; set; }

        [Display(Name = "Fecha de respuesta")]
        public DateTime? FechaRespuestaCotizacion { get; set; }

        [StringLength(250)]
        [Display(Name = "Motivo de rechazo")]
        public string? MotivoRechazoCotizacion { get; set; }

        public ICollection<DetallePedido> Detalles { get; set; } = new List<DetallePedido>();
    }
}
