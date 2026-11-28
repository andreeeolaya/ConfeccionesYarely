using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.ViewModels
{
    public class UsuarioEditViewModel : UsuarioBaseViewModel
    {
        public int IdUsuario { get; set; }

        [StringLength(128, MinimumLength = 12)]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string? Password { get; set; }

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar nueva contraseña")]
        public string? ConfirmarPassword { get; set; }
    }
}