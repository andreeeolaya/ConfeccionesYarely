namespace ConfeccionesYarely.Services
{
    public interface IAuditoriaService
    {
        Task RegistrarAsync(
            string accion,
            string modulo,
            string? descripcion = null,
            int? idUsuario = null);
    }
}