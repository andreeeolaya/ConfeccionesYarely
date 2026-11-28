using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            YarelyDbContext context,
            IPasswordService passwordService,
            IConfiguration configuration)
        {
            bool existeAdministrador = await context.Usuarios
                .AnyAsync(u => u.IdRol == RolIds.Administrador);

            if (existeAdministrador)
                return;

            string? password = configuration["AdminInicial:Password"];

            if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            {
                throw new InvalidOperationException(
                    "Configura una contraseña inicial de al menos 12 caracteres.");
            }

            var administrador = new Usuario
            {
                NombreCompleto = "Administrador del Sistema",
                NombreUsuario = "admin",
                PasswordHash = passwordService.HashPassword(password),
                IdRol = RolIds.Administrador,
                Estado = true,
                FechaRegistro = DateTime.Now
            };

            context.Usuarios.Add(administrador);

            await context.SaveChangesAsync();
        }
    }
}