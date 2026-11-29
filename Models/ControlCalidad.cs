using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models;

public class ControlCalidad
{
    public int Id { get; set; }

    [Required]
    public int OrdenProduccionId { get; set; }

    public OrdenProduccion? OrdenProduccion { get; set; }

    [Required]
    public int InspectorId { get; set; }

    public Usuario? Inspector { get; set; }

    [Required]
    [StringLength(20)]
    public string Resultado { get; set; } = "Pendiente";

    [Required]
    [StringLength(500)]
    public string Observaciones { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Correcciones { get; set; }

    public DateTime FechaInspeccion { get; set; } = DateTime.Now;

    public DateTime? FechaCorreccion { get; set; }
}
