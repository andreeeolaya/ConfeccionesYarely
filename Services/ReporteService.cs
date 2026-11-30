using ConfeccionesYarely.Data;
using ConfeccionesYarely.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace ConfeccionesYarely.Services;
public class ReporteService(YarelyDbContext db)
{
    public static readonly string[] Tipos = ["Pedidos", "Producción", "Plazos y entregas", "Materiales", "Compras", "Pagos y saldos"];
    private static string Fecha(DateTime d) => d.ToString("dd/MM/yyyy");
    private static string Dinero(decimal d) => d.ToString("0.00");
    public async Task GenerarAsync(ReporteViewModel m)
    {
        if (!Tipos.Contains(m.Tipo)) throw new InvalidOperationException("Seleccione un reporte válido.");
        if (m.Desde > m.Hasta || m.Hasta?.Date == DateTime.MaxValue.Date) throw new InvalidOperationException("Revise el intervalo de fechas.");
        var desde = m.Desde?.Date;
        var hasta = m.Hasta?.Date.AddDays(1);
        var buscar = m.Buscar?.Trim();
        if (m.Tipo == "Pedidos" || m.Tipo == "Plazos y entregas" || m.Tipo == "Pagos y saldos")
        {
            var q = db.Pedidos.AsNoTracking().Where(p => string.IsNullOrEmpty(buscar) || p.Cliente!.Nombre.Contains(buscar))
                .Where(p => string.IsNullOrEmpty(m.Estado) || p.Estado == m.Estado);
            if (m.Tipo == "Plazos y entregas")
                q = q.Where(p => (!desde.HasValue || p.FechaEntrega >= desde) && (!hasta.HasValue || p.FechaEntrega < hasta));
            else q = q.Where(p => (!desde.HasValue || p.FechaRegistro >= desde) && (!hasta.HasValue || p.FechaRegistro < hasta));
            var filas = await q.OrderByDescending(p => p.Id).Select(p => new {
                p.Id, Cliente = p.Cliente!.Nombre, p.Estado, p.FechaEntrega, p.FechaRegistro, p.Total,
                Pagado = db.Pagos.Where(x => x.PedidoId == p.Id && !x.Anulado).Sum(x => (decimal?)x.Monto) ?? 0,
                Unidades = p.Detalles.Sum(d => (int?)d.Cantidad) ?? 0,
                Entregado = db.DetallesEntrega.Where(d => d.Entrega!.PedidoId == p.Id).Sum(d => (int?)d.Cantidad) ?? 0,
                Ultima = db.Entregas.Where(e => e.PedidoId == p.Id).Max(e => (DateTime?)e.FechaEntrega)
            }).Take(501).ToListAsync();
            m.LimiteAlcanzado = filas.Count > 500;
            if (m.Tipo == "Pedidos") {
                m.Columnas = ["Pedido", "Cliente", "Estado", "Registro", "Entrega prevista", "Total"];
                m.Filas = filas.Take(500).Select(p => new[] { p.Id.ToString(), p.Cliente, p.Estado, Fecha(p.FechaRegistro), Fecha(p.FechaEntrega), Dinero(p.Total) }).ToList();
                m.Nota = "Fechas filtradas por registro del pedido. Importe total de las filas mostradas: " + Dinero(filas.Take(500).Sum(p => p.Total));
            } else if (m.Tipo == "Pagos y saldos") {
                m.Columnas = ["Pedido", "Cliente", "Estado", "Total", "Pagado vigente", "Saldo"];
                m.Filas = filas.Take(500).Select(p => new[] { p.Id.ToString(), p.Cliente, p.Estado, Dinero(p.Total), Dinero(p.Pagado), Dinero(p.Total - p.Pagado) }).ToList();
                m.Nota = "Fechas por registro del pedido. Pagos acumulados a la fecha, excluyendo anulados. Saldo de las filas mostradas: " + Dinero(filas.Take(500).Sum(p => p.Total - p.Pagado));
            } else {
                m.Columnas = ["Pedido", "Cliente", "Estado", "Plazo", "Unidades", "Entregadas", "Última entrega", "Situación"];
                m.Filas = filas.Take(500).Select(p => new[] { p.Id.ToString(), p.Cliente, p.Estado, Fecha(p.FechaEntrega), p.Unidades.ToString(), p.Entregado.ToString(), p.Ultima.HasValue ? Fecha(p.Ultima.Value) : "—", p.Estado == "Cancelado" ? "Cancelado" : p.Entregado >= p.Unidades && p.Unidades > 0 ? (p.Ultima?.Date > p.FechaEntrega.Date ? "Entregado fuera de plazo" : "Entregado a tiempo") : p.FechaEntrega.Date < DateTime.Today ? "Vencido" : "En plazo" }).ToList();
                m.Nota = "Fechas filtradas por entrega prevista; las unidades incluyen todas las entregas registradas.";
            }
        }
        else if (m.Tipo == "Producción") {
            var filas = await db.OrdenesProduccion.AsNoTracking()
                .Where(o => (!desde.HasValue || o.FechaCreacion >= desde) && (!hasta.HasValue || o.FechaCreacion < hasta))
                .Where(o => string.IsNullOrEmpty(m.Estado) || o.Estado == m.Estado)
                .Where(o => string.IsNullOrEmpty(buscar) || o.Pedido!.Cliente!.Nombre.Contains(buscar) || o.Responsable!.NombreCompleto.Contains(buscar))
                .OrderByDescending(o => o.Id).Select(o => new { o.Id, o.PedidoId, o.Estado, Responsable = o.Responsable == null ? "Sin asignar" : o.Responsable.NombreCompleto, o.FechaCreacion, o.FechaFin, Avance = o.Avances.Average(a => (double?)a.Porcentaje) ?? 0 }).Take(501).ToListAsync();
            m.Columnas = ["Orden", "Pedido", "Estado", "Responsable", "Creación", "Fin", "Avance medio %"];
            m.LimiteAlcanzado = filas.Count > 500;
            m.Filas = filas.Take(500).Select(o => new[] { o.Id.ToString(), o.PedidoId.ToString(), o.Estado, o.Responsable, Fecha(o.FechaCreacion), o.FechaFin.HasValue ? Fecha(o.FechaFin.Value) : "—", o.Avance.ToString("0.0") }).ToList();
            m.Nota = "Fechas por creación de la orden. Avance: promedio de los avances registrados.";
        }
        else if (m.Tipo == "Materiales") {
            var filas = await db.Materiales.AsNoTracking().Where(x => string.IsNullOrEmpty(buscar) || x.Nombre.Contains(buscar) || x.Codigo.Contains(buscar))
                .Where(x => string.IsNullOrEmpty(m.Estado) || (m.Estado == "Activo" && x.Activo) || (m.Estado == "Inactivo" && !x.Activo) || (m.Estado == "Bajo mínimo" && x.StockActual <= x.StockMinimo))
                .OrderBy(x => x.Nombre).Take(501).ToListAsync();
            m.Columnas = ["Código", "Material", "Unidad", "Stock", "Mínimo", "Costo unitario", "Situación"];
            m.LimiteAlcanzado = filas.Count > 500;
            m.Filas = filas.Take(500).Select(x => new[] { x.Codigo, x.Nombre, x.UnidadMedida, x.StockActual.ToString("0.###"), x.StockMinimo.ToString("0.###"), Dinero(x.CostoUnitario), !x.Activo ? "Inactivo" : x.StockActual <= x.StockMinimo ? "Bajo mínimo" : "Disponible" }).ToList();
            m.Nota = "Existencias actuales. Las fechas no se aplican a este reporte; estados: Activo, Inactivo o Bajo mínimo.";
        }
        else {
            var filas = await db.Compras.AsNoTracking().Include(c => c.Proveedor)
                .Where(c => (!desde.HasValue || c.FechaCompra >= desde) && (!hasta.HasValue || c.FechaCompra < hasta))
                .Where(c => string.IsNullOrEmpty(buscar) || c.Proveedor!.Nombre.Contains(buscar))
                .Where(c => string.IsNullOrEmpty(m.Estado) || c.Estado == m.Estado).OrderByDescending(c => c.Id).Take(501).ToListAsync();
            m.Columnas = ["Compra", "Proveedor", "Fecha", "Estado", "Total"];
            m.LimiteAlcanzado = filas.Count > 500;
            m.Filas = filas.Take(500).Select(c => new[] { c.Id.ToString(), c.Proveedor?.Nombre ?? "—", Fecha(c.FechaCompra), c.Estado, Dinero(c.Total) }).ToList();
            m.Nota = "Fechas por fecha de compra. Total de las filas mostradas: " + Dinero(filas.Take(500).Sum(c => c.Total));
        }
    }
}
