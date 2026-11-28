using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class DetallePedido
    {
        public int Id { get; set; }

        [Required]
        public int PedidoId { get; set; }

        public Pedido? Pedido { get; set; }

        [Required]
        [Display(Name = "Prenda")]
        public int PrendaId { get; set; }

        public Prenda? Prenda { get; set; }

        [Required]
        [Display(Name = "Talla")]
        public int TallaId { get; set; }

        public Talla? Talla { get; set; }

        [Required]
        [Display(Name = "Color")]
        public int ColorId { get; set; }

        public Color? Color { get; set; }

        [Display(Name = "Diseño")]
        public int? DiseñoId { get; set; }

        public Diseño? Diseño { get; set; }

        [Range(1, 100000)]
        public int Cantidad { get; set; } = 1;

        [Range(0.01, 99999999)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Precio unitario")]
        public decimal PrecioUnitario { get; set; }

        [Range(0, 99999999)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }
    }
}
