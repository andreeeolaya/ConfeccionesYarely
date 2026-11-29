namespace ConfeccionesYarely.Services;

public interface IInventarioService
{
    Task RegistrarCompraAsync(
        int proveedorId,
        IReadOnlyCollection<LineaCompraInput> lineas,
        string? observaciones);

    Task AjustarStockAsync(
        int materialId,
        decimal cantidad,
        string tipo,
        string motivo);

    Task RegistrarConsumoAsync(
        int ordenId,
        int materialId,
        decimal cantidad,
        string? observaciones);
}

public record LineaCompraInput(
    int MaterialId,
    decimal Cantidad,
    decimal PrecioUnitario);