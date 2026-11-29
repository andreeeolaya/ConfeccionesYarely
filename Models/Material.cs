using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models;

public class Material
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(40)]
    public string UnidadMedida { get; set; } = "unidad";

    [Column(TypeName = "decimal(18,3)")]
    public decimal StockActual { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal StockMinimo { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CostoUnitario { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<DetalleCompra> DetallesCompra { get; set; }
        = new List<DetalleCompra>();

    public ICollection<MovimientoInventario> Movimientos { get; set; }
        = new List<MovimientoInventario>();

    public ICollection<ConsumoMaterial> Consumos { get; set; }
        = new List<ConsumoMaterial>();
}
