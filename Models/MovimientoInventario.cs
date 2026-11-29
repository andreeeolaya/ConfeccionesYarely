using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models;

public class MovimientoInventario
{
    public int Id { get; set; }

    [Required]
    public int MaterialId { get; set; }

    public Material? Material { get; set; }

    [Required]
    [StringLength(15)]
    public string Tipo { get; set; } = "Entrada";

    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal StockAnterior { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal StockNuevo { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    public int? CompraId { get; set; }
    public Compra? Compra { get; set; }

    public int? OrdenProduccionId { get; set; }
    public OrdenProduccion? OrdenProduccion { get; set; }

    [StringLength(250)]
    public string? Motivo { get; set; }
}
