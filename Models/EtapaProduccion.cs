using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models;

public class EtapaProduccion
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    [Range(1, 99)]
    public int Orden { get; set; }

    public bool Activa { get; set; } = true;

    public ICollection<AvanceProduccion> Avances { get; set; }
        = new List<AvanceProduccion>();
}
