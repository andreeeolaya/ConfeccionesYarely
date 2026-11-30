using System.ComponentModel.DataAnnotations;
namespace ConfeccionesYarely.ViewModels;
public class ReporteViewModel
{
    public string Tipo { get; set; } = "Pedidos";
    public string? Buscar { get; set; }
    public string? Estado { get; set; }
    [DataType(DataType.Date)] public DateTime? Desde { get; set; }
    [DataType(DataType.Date)] public DateTime? Hasta { get; set; }
    public string[] Columnas { get; set; } = [];
    public List<string[]> Filas { get; set; } = [];
    public string? Nota { get; set; }
    public bool LimiteAlcanzado { get; set; }
}
