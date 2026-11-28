using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Prenda
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "La categoría es obligatoria.")]
        [Display(Name = "Categoría")]
        public int CategoriaPrendaId { get; set; }

        [Required(ErrorMessage = "El nombre de la prenda es obligatorio.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Descripcion { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0.01, 999999.99, ErrorMessage = "El precio base debe ser mayor que cero.")]
        public decimal PrecioBase { get; set; }

        public bool Activo { get; set; } = true;

        [ForeignKey(nameof(CategoriaPrendaId))]
        public CategoriaPrenda? CategoriaPrenda { get; set; }
    }
}
