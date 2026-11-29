using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models;

public class Proveedor
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Ruc { get; set; }

    [StringLength(100)]
    public string? Contacto { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(150)]
    public string? Correo { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Compra> Compras { get; set; }
        = new List<Compra>();
}
