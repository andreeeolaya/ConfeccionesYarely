using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Bitacora
    {
        [Key]
        public int IdBitacora { get; set; }
        [StringLength(100)]
        public string? Entidad { get; set; }
        [StringLength(100)]
        public string? RegistroId { get; set; }
        [StringLength(100)]
        public string? UsuarioNombre { get; set; }
        [StringLength(2000)]
        public string? CamposModificados { get; set; }

        public int? IdUsuario { get; set; }

        [ForeignKey(nameof(IdUsuario))]
        public Usuario? Usuario { get; set; }

        [Required]
        [StringLength(100)]
        public string Accion { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Modulo { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Descripcion { get; set; }

        [StringLength(45)]
        public string? DireccionIp { get; set; }

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    }
}
