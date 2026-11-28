using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models
{
    public class Talla
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El código de talla es obligatorio.")]
        [StringLength(15)]
        public string Codigo { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Descripcion { get; set; }

        public bool Activo { get; set; } = true;
    }
}
                        