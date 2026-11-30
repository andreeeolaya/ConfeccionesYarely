using System.ComponentModel.DataAnnotations;
namespace ConfeccionesYarely.Models;

public class Entrega
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }
    public DateTime FechaEntrega { get; set; } = DateTime.UtcNow;
    public int ResponsableId { get; set; }
    public Usuario? Responsable { get; set; }
    [Required, StringLength(120)]
    public string RecibidoPor { get; set; } = string.Empty;
    public bool Conformidad { get; set; }
    [StringLength(500)]
    public string? Observaciones { get; set; }
    public ICollection<DetalleEntrega> Detalles { get; set; } = new List<DetalleEntrega>();
}

public class DetalleEntrega
{
    public int Id { get; set; }
    public int EntregaId { get; set; }
    public Entrega? Entrega { get; set; }
    public int DetallePedidoId { get; set; }
    public DetallePedido? DetallePedido { get; set; }
    [Range(1, 100000)]
    public int Cantidad { get; set; }
}
