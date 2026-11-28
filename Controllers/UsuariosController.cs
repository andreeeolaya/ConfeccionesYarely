using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuariosController : Controller
    {
        private readonly YarelyDbContext _context;
        private readonly IPasswordService _passwordService;
        private readonly IAuditoriaService _auditoriaService;

        public UsuariosController(
            YarelyDbContext context,
            IPasswordService passwordService,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _passwordService = passwordService;
            _auditoriaService = auditoriaService;
        }

        // GET: Usuarios
        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuarios
                .Include(u => u.Rol)
                .AsNoTracking()
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();

            return View(usuarios);
        }

        // GET: Usuarios/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
                return NotFound();

            return View(usuario);
        }

        // GET: Usuarios/Create
        public async Task<IActionResult> Create()
        {
            await CargarRoles();

            return View(new UsuarioCreateViewModel());
        }

        // POST: Usuarios/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("NombreCompleto,NombreUsuario,Password,ConfirmarPassword,IdRol,Estado")]
            UsuarioCreateViewModel model)
        {
            model.NombreCompleto =
                model.NombreCompleto?.Trim() ?? string.Empty;

            model.NombreUsuario =
                model.NombreUsuario?.Trim() ?? string.Empty;

            await ValidarUsuario(
                model.NombreCompleto,
                model.NombreUsuario,
                model.IdRol);

            if (ModelState.IsValid)
            {
                var usuario = new Usuario
                {
                    NombreCompleto = model.NombreCompleto,
                    NombreUsuario = model.NombreUsuario,
                    PasswordHash = _passwordService.HashPassword(model.Password),
                    IdRol = model.IdRol,
                    Estado = model.Estado,
                    FechaRegistro = DateTime.Now
                };

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                try
                {
                    _context.Usuarios.Add(usuario);

                    await _context.SaveChangesAsync();

                    // Registrar creación del usuario
                    await _auditoriaService.RegistrarAsync(
                        accion: "CrearUsuario",
                        modulo: "Usuarios",
                        descripcion:
                            $"Usuario creado: {usuario.NombreUsuario}. " +
                            $"ID: {usuario.IdUsuario}. " +
                            $"Rol: {usuario.IdRol}. " +
                            $"Estado: {(usuario.Estado ? "Activo" : "Inactivo")}.");

                    await transaction.CommitAsync();

                    TempData["Mensaje"] =
                        "Usuario registrado correctamente.";

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    await transaction.RollbackAsync();

                    _context.ChangeTracker.Clear();

                    ModelState.AddModelError(
                        string.Empty,
                        "No se pudo registrar el usuario. Verifique los datos.");
                }
            }

            await CargarRoles(model.IdRol);

            return View(model);
        }

        // GET: Usuarios/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
                return NotFound();

            var model = new UsuarioEditViewModel
            {
                IdUsuario = usuario.IdUsuario,
                NombreCompleto = usuario.NombreCompleto,
                NombreUsuario = usuario.NombreUsuario,
                IdRol = usuario.IdRol,
                Estado = usuario.Estado
            };

            await CargarRoles(model.IdRol);

            return View(model);
        }

        // POST: Usuarios/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdUsuario,NombreCompleto,NombreUsuario,Password,ConfirmarPassword,IdRol,Estado")]
            UsuarioEditViewModel model)
        {
            if (id != model.IdUsuario)
                return NotFound();

            model.NombreCompleto =
                model.NombreCompleto?.Trim() ?? string.Empty;

            model.NombreUsuario =
                model.NombreUsuario?.Trim() ?? string.Empty;

            await using (var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable))
            {
                var usuario = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.IdUsuario == id);

                if (usuario == null)
                    return NotFound();

                await ValidarUsuario(
                    model.NombreCompleto,
                    model.NombreUsuario,
                    model.IdRol,
                    id);

                if (usuario.IdRol == RolIds.Administrador &&
                    usuario.Estado &&
                    (!model.Estado ||
                     model.IdRol != RolIds.Administrador))
                {
                    if (!await ExisteOtroAdministradorActivo(id))
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Debe existir al menos un administrador activo.");
                    }
                }

                if (ModelState.IsValid)
                {
                    // Conservar valores anteriores para la auditoría
                    string nombreCompletoAnterior = usuario.NombreCompleto;
                    string nombreUsuarioAnterior = usuario.NombreUsuario;
                    int rolAnterior = usuario.IdRol;
                    bool estadoAnterior = usuario.Estado;

                    bool cambioDatos =
                        nombreCompletoAnterior != model.NombreCompleto ||
                        nombreUsuarioAnterior != model.NombreUsuario;

                    bool cambioRol =
                        rolAnterior != model.IdRol;

                    bool cambioEstado =
                        estadoAnterior != model.Estado;

                    bool cambioPassword =
                        !string.IsNullOrEmpty(model.Password);

                    usuario.NombreCompleto = model.NombreCompleto;
                    usuario.NombreUsuario = model.NombreUsuario;
                    usuario.IdRol = model.IdRol;
                    usuario.Estado = model.Estado;

                    if (cambioPassword)
                    {
                        usuario.PasswordHash =
                            _passwordService.HashPassword(model.Password!);
                    }

                    try
                    {
                        await _context.SaveChangesAsync();

                        // Registrar actualización de datos
                        if (cambioDatos)
                        {
                            await _auditoriaService.RegistrarAsync(
                                accion: "ActualizarUsuario",
                                modulo: "Usuarios",
                                descripcion:
                                    $"Datos actualizados del usuario " +
                                    $"{usuario.NombreUsuario}. " +
                                    $"ID: {usuario.IdUsuario}. " +
                                    $"Nombre de usuario anterior: " +
                                    $"{nombreUsuarioAnterior}.");
                        }

                        // Registrar cambio de contraseña
                        if (cambioPassword)
                        {
                            await _auditoriaService.RegistrarAsync(
                                accion: "CambiarPassword",
                                modulo: "Usuarios",
                                descripcion:
                                    $"Contraseña actualizada del usuario " +
                                    $"{usuario.NombreUsuario}. " +
                                    $"ID: {usuario.IdUsuario}.");
                        }

                        // Registrar cambio de rol
                        if (cambioRol)
                        {
                            await _auditoriaService.RegistrarAsync(
                                accion: "CambiarRol",
                                modulo: "Usuarios",
                                descripcion:
                                    $"Rol modificado del usuario " +
                                    $"{usuario.NombreUsuario}. " +
                                    $"ID: {usuario.IdUsuario}. " +
                                    $"Rol anterior: {rolAnterior}. " +
                                    $"Rol nuevo: {usuario.IdRol}.");
                        }

                        // Registrar cambio de estado
                        if (cambioEstado)
                        {
                            await _auditoriaService.RegistrarAsync(
                                accion: usuario.Estado
                                    ? "ReactivarUsuario"
                                    : "DesactivarUsuario",
                                modulo: "Usuarios",
                                descripcion:
                                    $"Estado modificado del usuario " +
                                    $"{usuario.NombreUsuario}. " +
                                    $"ID: {usuario.IdUsuario}. " +
                                    $"Estado anterior: " +
                                    $"{(estadoAnterior ? "Activo" : "Inactivo")}. " +
                                    $"Estado nuevo: " +
                                    $"{(usuario.Estado ? "Activo" : "Inactivo")}.");
                        }

                        await transaction.CommitAsync();

                        TempData["Mensaje"] =
                            "Usuario actualizado correctamente.";

                        return RedirectToAction(nameof(Index));
                    }
                    catch (DbUpdateException)
                    {
                        await transaction.RollbackAsync();

                        _context.ChangeTracker.Clear();

                        ModelState.AddModelError(
                            string.Empty,
                            "No se pudo actualizar el usuario.");
                    }
                }
            }

            await CargarRoles(model.IdRol);

            return View(model);
        }

        // GET: Usuarios/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
                return NotFound();

            if (!usuario.Estado)
            {
                TempData["Error"] =
                    "El usuario ya se encuentra desactivado.";

                return RedirectToAction(nameof(Index));
            }

            return View(usuario);
        }

        // POST: Usuarios/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
                return NotFound();

            if (!usuario.Estado)
            {
                TempData["Error"] =
                    "El usuario ya se encuentra desactivado.";

                return RedirectToAction(nameof(Index));
            }

            if (usuario.IdRol == RolIds.Administrador)
            {
                if (!await ExisteOtroAdministradorActivo(id))
                {
                    TempData["Error"] =
                        "No se puede desactivar al último administrador activo.";

                    return RedirectToAction(nameof(Index));
                }
            }

            usuario.Estado = false;

            try
            {
                await _context.SaveChangesAsync();

                // Registrar desactivación del usuario
                await _auditoriaService.RegistrarAsync(
                    accion: "DesactivarUsuario",
                    modulo: "Usuarios",
                    descripcion:
                        $"Usuario desactivado: {usuario.NombreUsuario}. " +
                        $"ID: {usuario.IdUsuario}.");

                await transaction.CommitAsync();

                TempData["Mensaje"] =
                    "Usuario desactivado correctamente.";
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                TempData["Error"] =
                    "No se pudo desactivar el usuario.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Cargar los roles disponibles
        private async Task CargarRoles(int? idRol = null)
        {
            var roles = await _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            ViewData["IdRol"] = new SelectList(
                roles,
                "IdRol",
                "Nombre",
                idRol);
        }

        // Verificar que exista otro administrador activo
        private async Task<bool> ExisteOtroAdministradorActivo(
            int idUsuario)
        {
            return await _context.Usuarios
                .AnyAsync(u =>
                    u.IdUsuario != idUsuario &&
                    u.IdRol == RolIds.Administrador &&
                    u.Estado);
        }

        // Validaciones y reglas de negocio
        private async Task ValidarUsuario(
            string nombreCompleto,
            string nombreUsuario,
            int idRol,
            int? idUsuario = null)
        {
            if (string.IsNullOrWhiteSpace(nombreCompleto))
            {
                ModelState.AddModelError(
                    "NombreCompleto",
                    "El nombre completo es obligatorio.");
            }

            if (string.IsNullOrWhiteSpace(nombreUsuario))
            {
                ModelState.AddModelError(
                    "NombreUsuario",
                    "El nombre de usuario es obligatorio.");
            }

            bool usuarioDuplicado = await _context.Usuarios
                .AnyAsync(u =>
                    u.NombreUsuario == nombreUsuario &&
                    (idUsuario == null ||
                     u.IdUsuario != idUsuario));

            if (usuarioDuplicado)
            {
                ModelState.AddModelError(
                    "NombreUsuario",
                    "El nombre de usuario ya está registrado.");
            }

            bool existeRol = await _context.Roles
                .AnyAsync(r => r.IdRol == idRol);

            if (!existeRol)
            {
                ModelState.AddModelError(
                    "IdRol",
                    "El rol seleccionado no existe.");
            }
        }
    }
}