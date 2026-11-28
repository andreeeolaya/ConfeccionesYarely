using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ConfeccionesYarely.Controllers
{
    public class AccesoController : Controller
    {
        private readonly YarelyDbContext _context;
        private readonly IPasswordService _passwordService;
        private readonly IAuditoriaService _auditoriaService;

        public AccesoController(
            YarelyDbContext context,
            IPasswordService passwordService,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _passwordService = passwordService;
            _auditoriaService = auditoriaService;
        }

        // GET: Acceso/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel());
        }

        // POST: Acceso/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login(
            [Bind("NombreUsuario,Password")] LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string nombreUsuario = model.NombreUsuario.Trim();

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.NombreUsuario == nombreUsuario &&
                    u.Estado);

            if (usuario == null ||
                usuario.Rol == null ||
                !_passwordService.VerifyPassword(
                    model.Password,
                    usuario.PasswordHash))
            {
                // Registrar intento fallido de inicio de sesión
                await _auditoriaService.RegistrarAsync(
                    accion: "InicioSesionFallido",
                    modulo: "Acceso",
                    descripcion: "Intento de inicio de sesión con credenciales inválidas.");

                ModelState.AddModelError(
                    string.Empty,
                    "El nombre de usuario o la contraseña son incorrectos.");

                return View(model);
            }

            string huellaSeguridad = GenerarHuellaSeguridad(
                usuario.PasswordHash);

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    usuario.IdUsuario.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    usuario.NombreUsuario),

                new Claim(
                    ClaimTypes.GivenName,
                    usuario.NombreCompleto),

                new Claim(
                    ClaimTypes.Role,
                    usuario.Rol.Nombre),

                new Claim(
                    "HuellaSeguridad",
                    huellaSeguridad)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties
            {
                IsPersistent = false,
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                properties);

            // Registrar inicio de sesión exitoso
            await _auditoriaService.RegistrarAsync(
                accion: "InicioSesionExitoso",
                modulo: "Acceso",
                descripcion: "El usuario inició sesión correctamente.",
                idUsuario: usuario.IdUsuario);

            return RedirectToAction("Index", "Home");
        }

        // POST: Acceso/Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            try
            {
                // Registrar cierre de sesión
                await _auditoriaService.RegistrarAsync(
                    accion: "CierreSesion",
                    modulo: "Acceso",
                    descripcion: "El usuario cerró su sesión.");
            }
            finally
            {
                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }

            return RedirectToAction(nameof(Login));
        }

        // GET: Acceso/AccesoDenegado
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> AccesoDenegado()
        {
            // Registrar acceso denegado
            await _auditoriaService.RegistrarAsync(
                accion: "AccesoDenegado",
                modulo: "Acceso",
                descripcion: "Se mostró la pantalla de acceso denegado al usuario.");

            Response.StatusCode = StatusCodes.Status403Forbidden;

            return View();
        }

        // Generar huella para validar la sesión
        private static string GenerarHuellaSeguridad(
            string passwordHash)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(passwordHash);

            byte[] hash = SHA256.HashData(bytes);

            return Convert.ToBase64String(hash);
        }
    }
}