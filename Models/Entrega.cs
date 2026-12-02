using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models
{
    public class Entrega
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Pedido")]
        public int PedidoId { get; set; }

        public Pedido? Pedido { get; set; }

        [Required]
        [Display(Name = "Detalle del pedido")]
        public int DetallePedidoId { get; set; }

        public DetallePedido? DetallePedido { get; set; }

        [Required]
        [Display(Name = "Fecha de entrega")]
        public DateTime FechaEntrega { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "La cantidad debe ser mayor a 0.")]
        [Display(Name = "Cantidad entregada")]
        public int CantidadEntregada { get; set; }

        [Required]
        [Display(Name = "Responsable")]
        public int ResponsableId { get; set; }

        public Usuario? Responsable { get; set; }

        [Required(ErrorMessage = "El nombre del receptor es obligatorio.")]
        [StringLength(120)]
        [Display(Name = "Recibido por")]
        public string RecibidoPor { get; set; } = string.Empty;

        [Display(Name = "Conformidad del cliente")]
        public bool ConformidadCliente { get; set; }

        [StringLength(500)]
        public string? Observaciones { get; set; }
    }
}