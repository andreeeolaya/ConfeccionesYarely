using System.ComponentModel.DataAnnotations;
using ConfeccionesYarely.Models;
namespace ConfeccionesYarely.ViewModels;
public class EntregaViewModel
{
    public int PedidoId { get; set; }
    [Required, StringLength(120), Display(Name = "Recibido por")]
    public string RecibidoPor { get; set; } = string.Empty;
    public bool Conformidad { get; set; }
    [StringLength(500)]
    public string? Observaciones { get; set; }
    public List<LineaEntregaViewModel> Lineas { get; set; } = [];
    public Pedido? Pedido { get; set; }
    public List<Entrega> Historial { get; set; } = [];
}
public class LineaEntregaViewModel
{
    public int DetallePedidoId { get; set; }
    public string? Descripcion { get; set; }
    public int Pendiente { get; set; }
    [Range(0, 100000)]
    public int Cantidad { get; set; }
}
