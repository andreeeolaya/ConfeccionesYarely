using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models;

public class AvanceProduccion
{
    public int Id { get; set; }

    [Required]
    public int OrdenProduccionId { get; set; }

    public OrdenProduccion? OrdenProduccion { get; set; }

    [Required]
    public int EtapaProduccionId { get; set; }

    public EtapaProduccion? EtapaProduccion { get; set; }

    public int? OperarioId { get; set; }

    public Usuario? Operario { get; set; }

    [Required]
    [StringLength(25)]
    public string Estado { get; set; } = "Pendiente";

    [Range(0, 100)]
    public int Porcentaje { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    public DateTime? FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }
}
