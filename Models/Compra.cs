using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models;

public class Compra
{
    public int Id { get; set; }

    [Required]
    public int ProveedorId { get; set; }

    public Proveedor? Proveedor { get; set; }

    public DateTime FechaCompra { get; set; } = DateTime.Now;

    [Required]
    [StringLength(25)]
    public string Estado { get; set; } = "Registrada";

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }

    public ICollection<DetalleCompra> Detalles { get; set; }
        = new List<DetalleCompra>();
}
