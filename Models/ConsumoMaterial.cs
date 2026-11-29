using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models;

public class ConsumoMaterial
{
    public int Id { get; set; }

    [Required]
    public int OrdenProduccionId { get; set; }

    public OrdenProduccion? OrdenProduccion { get; set; }

    [Required]
    public int MaterialId { get; set; }

    public Material? Material { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CostoUnitario { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    [StringLength(250)]
    public string? Observaciones { get; set; }
}
