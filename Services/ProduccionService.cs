using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Services;

public class ProduccionService : IProduccionService
{
    private readonly YarelyDbContext _db;

    public ProduccionService(YarelyDbContext db)
    {
        _db = db;
    }

  
    public async Task<OrdenProduccion> CrearOrdenAsync(
        int pedidoId,
        int? responsableId,
        string? observaciones)
    {
        await using var tx =
            await _db.Database.BeginTransactionAsync();

        var pedido = await _db.Pedidos
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Id == pedidoId);

        if (pedido == null)
            throw new InvalidOperationException(
                "Pedido no encontrado.");

        if (pedido.Estado != "Confirmado" &&
            pedido.Estado != "En producción")
        {
            throw new InvalidOperationException(
                "Solo se pueden generar órdenes para pedidos confirmados.");
        }

        bool existe = await _db.OrdenesProduccion
            .AnyAsync(o => o.PedidoId == pedidoId);

        if (existe)
        {
            throw new InvalidOperationException(
                "Este pedido ya tiene una orden de producción.");
        }

        if (responsableId.HasValue)
        {
            bool responsableExiste =
                await _db.Usuarios.AnyAsync(u =>
                    u.IdUsuario == responsableId &&
                    u.Estado);

            if (!responsableExiste)
            {
                throw new InvalidOperationException(
                    "El responsable seleccionado no está activo.");
            }
        }

        var etapas = await _db.EtapasProduccion
            .Where(e => e.Activa)
            .OrderBy(e => e.Orden)
            .ToListAsync();

        if (!etapas.Any())
        {
            throw new InvalidOperationException(
                "No hay etapas activas configuradas.");
        }

        var orden = new OrdenProduccion
        {
            PedidoId = pedidoId,
            ResponsableId = responsableId,
            Estado = "Pendiente",
            FechaCreacion = DateTime.Now,
            Observaciones = observaciones
        };

        _db.OrdenesProduccion.Add(orden);

        await _db.SaveChangesAsync();

        foreach (var etapa in etapas)
        {
            var avance = new AvanceProduccion
            {
                OrdenProduccionId = orden.Id,
                EtapaProduccionId = etapa.Id,
                OperarioId = null,
                Estado = "Pendiente",
                Porcentaje = 0
            };

            _db.AvancesProduccion.Add(avance);
        }

        pedido.Estado = "En producción";

        await _db.SaveChangesAsync();

        await tx.CommitAsync();

        return orden;
    }

    
    public async Task RegistrarAvanceAsync(
        int ordenId,
        int etapaId,
        int operarioId,
        int porcentaje,
        string estado,
        string? observaciones)
    {
        if (porcentaje < 0 || porcentaje > 100)
        {
            throw new InvalidOperationException(
                "El avance debe estar entre 0 y 100.");
        }

        if (estado != "Pendiente" &&
            estado != "En proceso" &&
            estado != "Finalizada")
        {
            throw new InvalidOperationException(
                "Estado de etapa no válido.");
        }

        var orden = await _db.OrdenesProduccion
            .FirstOrDefaultAsync(o => o.Id == ordenId);

        if (orden == null)
            throw new InvalidOperationException(
                "Orden inexistente.");

        if (orden.Estado == "Cancelada" ||
            orden.Estado == "Finalizada")
        {
            throw new InvalidOperationException(
                "La orden ya no admite avances.");
        }

        var operario = await _db.Usuarios
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u =>
                u.IdUsuario == operarioId &&
                u.Estado &&
                u.Rol!.Nombre == "Operario");

        if (operario == null)
        {
            throw new InvalidOperationException(
                "El usuario debe tener el rol Operario y estar activo.");
        }

        var etapa = await _db.EtapasProduccion
            .FindAsync(etapaId);

        if (etapa == null)
            throw new InvalidOperationException(
                "Etapa no existe.");

        var avance = await _db.AvancesProduccion
            .FirstOrDefaultAsync(a =>
                a.OrdenProduccionId == ordenId &&
                a.EtapaProduccionId == etapaId);

        if (avance == null)
        {
            avance = new AvanceProduccion
            {
                OrdenProduccionId = ordenId,
                EtapaProduccionId = etapaId
            };

            _db.AvancesProduccion.Add(avance);
        }

        avance.OperarioId = operarioId;
        avance.Porcentaje = porcentaje;
        avance.Estado = estado;
        avance.Observaciones = observaciones;

        if (estado == "En proceso")
        {
            avance.FechaInicio ??= DateTime.Now;
            orden.FechaInicio ??= DateTime.Today;
            orden.Estado = "En proceso";
        }

        if (estado == "Finalizada")
        {
            if (porcentaje != 100)
            {
                throw new InvalidOperationException(
                    "Una etapa finalizada debe tener 100%.");
            }

            avance.FechaFin = DateTime.Now;
        }

        await _db.SaveChangesAsync();

        var avances = await _db.AvancesProduccion
            .Where(a => a.OrdenProduccionId == ordenId)
            .ToListAsync();

        if (avances.Count > 0 &&
            avances.All(a => a.Estado == "Finalizada"))
        {
            orden.Estado = "Control de calidad";

            var pedido = await _db.Pedidos
                .FindAsync(orden.PedidoId);

            if (pedido != null)
            {
                pedido.Estado = "Control de calidad";
            }
        }

        await _db.SaveChangesAsync();
    }

    // CONTROL DE CALIDAD
    public async Task RegistrarControlCalidadAsync(
        int ordenId,
        int inspectorId,
        string resultado,
        string observaciones,
        string? correcciones)
    {
        if (resultado != "Aprobado" &&
            resultado != "Rechazado" &&
            resultado != "Pendiente")
        {
            throw new InvalidOperationException(
                "Resultado no válido.");
        }

        var orden = await _db.OrdenesProduccion
            .Include(o => o.Avances)
            .FirstOrDefaultAsync(o => o.Id == ordenId);

        if (orden == null)
            throw new InvalidOperationException(
                "Orden no encontrada.");

        if (resultado == "Aprobado" &&
            orden.Avances.Any(a =>
                a.Estado != "Finalizada"))
        {
            throw new InvalidOperationException(
                "No se puede aprobar: todas las etapas deben estar finalizadas.");
        }

        bool inspectorValido = await _db.Usuarios
            .AnyAsync(u =>
                u.IdUsuario == inspectorId &&
                u.Estado);

        if (!inspectorValido)
        {
            throw new InvalidOperationException(
                "Inspector no válido.");
        }

        var control = new ControlCalidad
        {
            OrdenProduccionId = ordenId,
            InspectorId = inspectorId,
            Resultado = resultado,
            Observaciones = observaciones.Trim(),
            Correcciones = correcciones?.Trim(),
            FechaInspeccion = DateTime.Now
        };

        _db.ControlesCalidad.Add(control);

        if (resultado == "Aprobado")
        {
            orden.Estado = "Finalizada";
            orden.FechaFin = DateTime.Today;

            var pedido = await _db.Pedidos
                .FindAsync(orden.PedidoId);

            if (pedido != null)
                pedido.Estado = "Listo para entrega";
        }

        if (resultado == "Rechazado")
        {
            orden.Estado = "En proceso";

            var pedido = await _db.Pedidos
                .FindAsync(orden.PedidoId);

            if (pedido != null)
                pedido.Estado = "En producción";
        }

        await _db.SaveChangesAsync();
    }
}
