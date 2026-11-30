using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ConfeccionesYarely.Models
{
    public class Diseño
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del diseño es obligatorio.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Descripcion { get; set; }

        [StringLength(255)]
        public string? Referencia { get; set; }

        public bool Aprobado { get; set; } = false;

        public DateTime? FechaAprobacion { get; set; }

        public int? AprobadoPorId { get; set; }

        [ForeignKey(nameof(AprobadoPorId))]
        public Usuario? AprobadoPor { get; set; }

        public bool Activo { get; set; } = true;
    }
}
