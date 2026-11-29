using ConfeccionesYarely.Models;

namespace ConfeccionesYarely.Services;

public interface IProduccionService
{
    Task<OrdenProduccion> CrearOrdenAsync(
        int pedidoId,
        int? responsableId,
        string? observaciones);

    Task RegistrarAvanceAsync(
        int ordenId,
        int etapaId,
        int operarioId,
        int porcentaje,
        string estado,
        string? observaciones);

    Task RegistrarControlCalidadAsync(
        int ordenId,
        int inspectorId,
        string resultado,
        string observaciones,
        string? correcciones);
}
