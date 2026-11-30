using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Pago
    {
        public int Id { get; set; }
        [Required, StringLength(20)]
        public string Tipo { get; set; } = "Adelanto";
        public int? RegistradoPorId { get; set; }
        public Usuario? RegistradoPor { get; set; }
        public bool Anulado { get; set; }
        public DateTime? FechaAnulacion { get; set; }
        public int? AnuladoPorId { get; set; }
        public Usuario? AnuladoPor { get; set; }
        [StringLength(200)]
        public string? MotivoAnulacion { get; set; }

        [Required]
        public int PedidoId { get; set; }

        public Pedido? Pedido { get; set; }

        [Required(ErrorMessage = "El monto es obligatorio.")]
        [Range(0.01, 99999999, ErrorMessage = "El monto debe ser mayor a 0.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }

        [Display(Name = "Fecha de pago")]
        public DateTime FechaPago { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "El método de pago es obligatorio.")]
        [StringLength(40)]
        [Display(Name = "Método")]
        public string Metodo { get; set; } = "Efectivo";

        [StringLength(200)]
        public string? Observacion { get; set; }
    }
}

