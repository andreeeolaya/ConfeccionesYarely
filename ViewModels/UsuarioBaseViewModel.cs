using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.ViewModels
{
    public class UsuarioBaseViewModel
    {
        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [StringLength(100)]
        [Display(Name = "Nombre completo")]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(50)]
        [Display(Name = "Nombre de usuario")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Seleccione un rol.")]
        [Display(Name = "Rol")]
        public int IdRol { get; set; }

        [Display(Name = "Estado")]
        public bool Estado { get; set; } = true;
    }
}