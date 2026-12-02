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
            // Validar datos obligatorios
            if (string.IsNullOrWhiteSpace(accion))
            {
                throw new ArgumentException(
                    "La acción de auditoría es obligatoria.",
                    nameof(accion));
            }

            if (string.IsNullOrWhiteSpace(modulo))
            {
                throw new ArgumentException(
                    "El módulo de auditoría es obligatorio.",
                    nameof(modulo));
            }

            accion = accion.Trim();
            modulo = modulo.Trim();

            if (accion.Length > 100)
            {
                throw new ArgumentException(
                    "La acción no puede superar los 100 caracteres.",
                    nameof(accion));
            }

            if (modulo.Length > 50)
            {
                throw new ArgumentException(
                    "El módulo no puede superar los 50 caracteres.",
                    nameof(modulo));
            }

            var httpContext = _httpContextAccessor.HttpContext;

            // Obtener el usuario autenticado
            if (idUsuario == null &&
                httpContext?.User.Identity?.IsAuthenticated == true)
            {
                var usuarioSesion = httpContext.User
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (int.TryParse(usuarioSesion, out int id) &&
                    id > 0)
                {
                    idUsuario = id;
                }
            }

            if (idUsuario.HasValue && idUsuario.Value <= 0)
            {
                throw new ArgumentException(
                    "El identificador del usuario no es válido.",
                    nameof(idUsuario));
            }

            // Obtener la dirección IP
            string? direccionIp = httpContext?
                .Connection.RemoteIpAddress?.ToString();

            // Normalizar campos opcionales
            descripcion = LimitarTexto(descripcion, 500);
            direccionIp = LimitarTexto(direccionIp, 45);

            // Crear registro de auditoría
            var bitacora = new Bitacora
            {
                IdUsuario = idUsuario,
                Accion = accion,
                Modulo = modulo,
                Descripcion = descripcion,
                DireccionIp = direccionIp,
                FechaRegistro = DateTime.UtcNow
            };

            _context.Bitacoras.Add(bitacora);

            // Participar en la transacción existente,
            // cuando la operación tenga una activa.
            await _context.SaveChangesAsync();
        }

        private static string? LimitarTexto(
            string? texto,
            int longitudMaxima)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return null;
            }

            texto = texto.Trim();

            if (texto.Length > longitudMaxima)
            {
                return texto.Substring(
                    0, longitudMaxima);
            }

            return texto;
        }
    }
}