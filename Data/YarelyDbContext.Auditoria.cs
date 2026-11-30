using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ConfeccionesYarely.Data;

public partial class YarelyDbContext
{
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var http = _http?.HttpContext;
        if (http?.User.Identity?.IsAuthenticated != true ||
            !int.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        ChangeTracker.DetectChanges();
        var cambios = ChangeTracker.Entries()
            .Where(e => e.Entity is not Bitacora && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => new { Entry = e, Estado = e.State,
                // Solo nombres de campos; no se copian contraseñas, documentos ni datos personales.
                Campos = string.Join(", ", e.Properties.Where(p => e.State != EntityState.Modified || p.IsModified)
                    .Select(p => p.Metadata.Name).Where(n => !n.Contains("Password", StringComparison.OrdinalIgnoreCase))) }).ToList();
        if (cambios.Count == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        var propia = Database.CurrentTransaction == null;
        await using var tx = propia ? await Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var resultado = await base.SaveChangesAsync(true, cancellationToken);
            foreach (var cambio in cambios)
            {
                var entidad = cambio.Entry.Metadata.ClrType.Name;
                var clave = string.Join(",", cambio.Entry.Properties.Where(p => p.Metadata.IsPrimaryKey()).Select(p => p.CurrentValue));
                Bitacoras.Add(new Bitacora {
                    IdUsuario = usuarioId, UsuarioNombre = http.User.Identity.Name,
                    Accion = cambio.Estado == EntityState.Added ? "Crear" : cambio.Estado == EntityState.Deleted ? "Eliminar" : "Modificar",
                    Modulo = entidad, Entidad = entidad, RegistroId = clave.Length <= 100 ? clave : clave[..100],
                    Descripcion = $"Operación sobre {entidad} #{clave}",
                    CamposModificados = cambio.Campos.Length <= 2000 ? cambio.Campos : cambio.Campos[..2000],
                    DireccionIp = http.Connection.RemoteIpAddress?.ToString(), FechaRegistro = DateTime.UtcNow
                });
            }
            await base.SaveChangesAsync(true, cancellationToken);
            if (tx != null) await tx.CommitAsync(cancellationToken);
            return resultado;
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
