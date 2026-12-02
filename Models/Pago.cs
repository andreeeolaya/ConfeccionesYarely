using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Pago
    {
        public int Id { get; set; }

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

        [Required(ErrorMessage = "El tipo de pago es obligatorio.")]
        [StringLength(30)]
        [RegularExpression("^(Anticipo|Abono|Pago final)$",
            ErrorMessage = "El tipo de pago no es válido.")]
        [Display(Name = "Tipo de pago")]
        public string TipoPago { get; set; } = "Anticipo";

        [StringLength(100)]
        [Display(Name = "Número de referencia")]
        public string? NumeroReferencia { get; set; }

        [Display(Name = "Registrado por")]
        public int? RegistradoPorId { get; set; }

        public Usuario? RegistradoPor { get; set; }

        [StringLength(200)]
        public string? Observacion { get; set; }
    }
}