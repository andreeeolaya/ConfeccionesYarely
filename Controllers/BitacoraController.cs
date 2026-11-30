using ConfeccionesYarely.Data;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace ConfeccionesYarely.Controllers;
[Authorize(Roles = "Administrador")]
public class BitacoraController(YarelyDbContext db) : Controller
{
    public async Task<IActionResult> Index(BitacoraViewModel m)
    {
        m.Usuarios = await db.Usuarios.AsNoTracking().OrderBy(u => u.NombreUsuario)
            .Select(u => new Models.Usuario { IdUsuario = u.IdUsuario, NombreUsuario = u.NombreUsuario }).ToListAsync();
        if (m.Desde > m.Hasta || m.Hasta?.Date == DateTime.MaxValue.Date) ModelState.AddModelError("", "Revise el intervalo de fechas.");
        if (!ModelState.IsValid) return View(m);
        m.Pagina = Math.Clamp(m.Pagina, 1, 100000);
        var hasta = m.Hasta?.Date.AddDays(1);
        var desde = m.Desde?.Date;
        var q = db.Bitacoras.AsNoTracking().Include(b => b.Usuario)
            .Where(b => !m.UsuarioId.HasValue || b.IdUsuario == m.UsuarioId)
            .Where(b => string.IsNullOrEmpty(m.Modulo) || b.Modulo.Contains(m.Modulo))
            .Where(b => string.IsNullOrEmpty(m.Accion) || b.Accion.Contains(m.Accion))
            .Where(b => (!desde.HasValue || b.FechaRegistro >= desde) && (!hasta.HasValue || b.FechaRegistro < hasta));
        m.Registros = await q.OrderByDescending(b => b.FechaRegistro).ThenByDescending(b => b.IdBitacora).Skip((m.Pagina - 1) * 50).Take(51).ToListAsync();
        m.HaySiguiente = m.Registros.Count > 50;
        m.Registros = m.Registros.Take(50).ToList();
        return View(m);
    }
}
