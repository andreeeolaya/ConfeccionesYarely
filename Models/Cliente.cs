using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.Models
{
    public class Cliente
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El tipo de cliente es obligatorio.")]
        [StringLength(30)]
        public string Tipo { get; set; } = "Particular";

        [Required(ErrorMessage = "El nombre o razón social es obligatorio.")]
        [StringLength(120)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El documento es obligatorio.")]
        [StringLength(20)]
        public string Documento { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Contacto { get; set; }

        public bool Activo { get; set; } = true;
    }
}
