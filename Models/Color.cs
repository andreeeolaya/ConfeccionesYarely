using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models
{
    public class Color
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del color es obligatorio.")]
        [StringLength(50)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(15)]
        public string? CodigoHex { get; set; }

        public bool Activo { get; set; } = true;
    }
}
