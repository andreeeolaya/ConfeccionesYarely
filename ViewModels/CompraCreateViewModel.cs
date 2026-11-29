using System.ComponentModel.DataAnnotations;

namespace ConfeccionesYarely.ViewModels;

public class CompraCreateViewModel
{
    [Required]
    public int ProveedorId { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }

    public List<CompraLineaViewModel> Lineas { get; set; }
        = new List<CompraLineaViewModel>();
}

public class CompraLineaViewModel
{
    [Required]
    public int MaterialId { get; set; }

    [Range(0.001, 999999)]
    public decimal Cantidad { get; set; }

    [Range(0.01, 999999)]
    public decimal PrecioUnitario { get; set; }
}