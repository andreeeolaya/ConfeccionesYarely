using ConfeccionesYarely.Models;
using System.ComponentModel.DataAnnotations;
namespace ConfeccionesYarely.ViewModels;
public class BitacoraViewModel
{
    public int? UsuarioId { get; set; }
    public string? Modulo { get; set; }
    public string? Accion { get; set; }
    [DataType(DataType.Date)] public DateTime? Desde { get; set; }
    [DataType(DataType.Date)] public DateTime? Hasta { get; set; }
    public int Pagina { get; set; } = 1;
    public bool HaySiguiente { get; set; }
    public List<Bitacora> Registros { get; set; } = [];
    public List<Usuario> Usuarios { get; set; } = [];
}
