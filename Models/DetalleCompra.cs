using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models;

public class DetalleCompra
{
    public int Id { get; set; }

    [Required]
    public int CompraId { get; set; }

    public Compra? Compra { get; set; }

    [Required]
    public int MaterialId { get; set; }

    public Material? Material { get; set; }

    [Range(0.001, 999999999)]
    public decimal Cantidad { get; set; }

    [Range(0.01, 999999999)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecioUnitario { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }
}
