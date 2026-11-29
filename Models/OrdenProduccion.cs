using System.ComponentModel.DataAnnotations;
namespace ConfeccionesYarely.Models
{
    public class OrdenProduccion
    {

        public int Id { get; set; }

        [Required]
        public int PedidoId { get; set; }
        public Pedido? Pedido { get; set; }

        [Required]
        [StringLength(30)]
        public string Estado { get; set; } = "Pendiente";

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [DataType(DataType.Date)]
        public DateTime? FechaInicio { get; set; }

        [DataType(DataType.Date)]
        public DateTime? FechaFin { get; set; }

        public int? ResponsableId { get; set; }
        public Usuario? Responsable { get; set; }

        [StringLength(500)]
        public string? Observaciones { get; set; }

        public ICollection<AvanceProduccion> Avances { get; set; }
            = new List<AvanceProduccion>();

        public ICollection<ControlCalidad> ControlesCalidad { get; set; }
            = new List<ControlCalidad>();

        public ICollection<ConsumoMaterial> Consumos { get; set; }
            = new List<ConsumoMaterial>();
    }
}
