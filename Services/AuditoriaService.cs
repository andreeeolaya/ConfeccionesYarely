using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using System.Security.Claims;

namespace ConfeccionesYarely.Services
{
    public class AuditoriaService : IAuditoriaService
    {
        private readonly YarelyDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditoriaService(
            YarelyDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task RegistrarAsync(
            string accion,
            string modulo,
            string? descripcion = null,
            int? idUsuario = null)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            // Obtener el usuario autenticado
            if (idUsuario == null &&
                httpContext?.User.Identity?.IsAuthenticated == true)
            {
                var usuarioSesion = httpContext.User
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (int.TryParse(usuarioSesion, out int id))
                {
                    idUsuario = id;
                }
            }

            // Obtener la dirección IP
            string? direccionIp = httpContext?
                .Connection.RemoteIpAddress?.ToString();

            // Crear el registro de auditoría
            var bitacora = new Bitacora
            {
                IdUsuario = idUsuario,
                UsuarioNombre = httpContext?.User.Identity?.Name,
                Accion = accion,
                Modulo = modulo,
                Descripcion = descripcion,
                DireccionIp = direccionIp,
                FechaRegistro = DateTime.UtcNow
            };

            _context.Bitacoras.Add(bitacora);

            await _context.SaveChangesAsync();
        }
    }
}
