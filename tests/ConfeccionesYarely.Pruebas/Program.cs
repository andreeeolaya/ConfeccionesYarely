using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using ConfeccionesYarely.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using System.Security.Claims;

var pruebas = new List<(string Nombre, Func<Fixture, Task> Ejecutar)>
{
    ("Reportes muestran producción, compras, existencias y entregas", async f => {
        f.Db.Materiales.Add(new Material { Codigo = "TELA", Nombre = "Tela", StockActual = 5, StockMinimo = 10 });
        f.Db.Compras.Add(new Compra { Proveedor = new Proveedor { Nombre = "Proveedor prueba" }, Total = 25 });
        f.Db.OrdenesProduccion.Add(new OrdenProduccion { PedidoId = f.PedidoId, ResponsableId = f.UsuarioId,
            Avances = [new AvanceProduccion { EtapaProduccionId = 1, Porcentaje = 50 }] });
        await f.Db.SaveChangesAsync();
        await f.Entregas.RegistrarAsync(f.Entrega(4), f.UsuarioId);
        foreach (var tipo in ReporteService.Tipos) {
            var m = new ReporteViewModel { Tipo = tipo }; await new ReporteService(f.Db).GenerarAsync(m);
            Igual(1, m.Filas.Count);
            if (tipo == "Plazos y entregas") Igual("4", m.Filas[0][5]);
            if (tipo == "Producción") Igual(50d.ToString("0.0"), m.Filas[0][6]);
        }
    }),
    ("Restricciones impiden borrar pedidos con pagos", async f => {
        await f.Pagos.RegistrarAsync(f.PedidoId, 10, "Efectivo", "Adelanto", null, f.UsuarioId);
        f.Db.ChangeTracker.Clear();
        try {
            f.Db.Pedidos.Remove((await f.Db.Pedidos.FindAsync(f.PedidoId))!);
            await f.Db.SaveChangesAsync(); throw new Exception("Debió proteger el historial");
        } catch (DbUpdateException) { }
        f.Db.ChangeTracker.Clear(); Igual(1, await f.Db.Pagos.CountAsync());
    }),
    ("Bitácora exige administrador y anulación tiene antifalsificación", f => {
        var permiso = Attribute.GetCustomAttribute(typeof(ConfeccionesYarely.Controllers.BitacoraController), typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute)) as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
        Igual("Administrador", permiso!.Roles!);
        var metodo = typeof(ConfeccionesYarely.Controllers.PagosController).GetMethod("EliminarPago")!;
        Igual(true, Attribute.IsDefined(metodo, typeof(Microsoft.AspNetCore.Mvc.ValidateAntiForgeryTokenAttribute)));
        var rol = Attribute.GetCustomAttribute(metodo, typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute)) as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
        Igual("Administrador", rol!.Roles!);
        return Task.CompletedTask;
    }),
    ("Adelanto y abono acumulan sin superar el total", async f => {
        await f.Pagos.RegistrarAsync(f.PedidoId, 30, "Efectivo", "Adelanto", null, f.UsuarioId);
        await f.Pagos.RegistrarAsync(f.PedidoId, 70, "Transferencia", "Abono", null, f.UsuarioId);
        Igual(100m, (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Adelanto);
        Igual(2, await f.Db.Pagos.CountAsync());
    }),
    ("Rechaza cero, negativos, exceso y fracciones de céntimo", async f => {
        foreach (var importe in new[] { 0m, -1m, 100.01m, 0.001m })
            await Rechaza(() => f.Pagos.RegistrarAsync(f.PedidoId, importe, "Efectivo", "Adelanto", null, f.UsuarioId));
        Igual(0, await f.Db.Pagos.CountAsync());
    }),
    ("Rechaza método y tipo inválidos", async f => {
        await Rechaza(() => f.Pagos.RegistrarAsync(f.PedidoId, 10, "Otro", "Adelanto", null, f.UsuarioId));
        await Rechaza(() => f.Pagos.RegistrarAsync(f.PedidoId, 10, "Efectivo", "Otro", null, f.UsuarioId));
    }),
    ("No cobra pedidos cancelados ni cerrados", async f => {
        var p = (await f.Db.Pedidos.FindAsync(f.PedidoId))!;
        foreach (var estado in new[] { EstadosPedido.Cancelado, EstadosPedido.Entregado }) {
            p.Estado = estado; await f.Db.SaveChangesAsync();
            await Rechaza(() => f.Pagos.RegistrarAsync(f.PedidoId, 10, "Efectivo", "Abono", null, f.UsuarioId));
        }
    }),
    ("No cobra pedidos con total cero", async f => {
        (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Total = 0; await f.Db.SaveChangesAsync();
        await Rechaza(() => f.Pagos.RegistrarAsync(f.PedidoId, 1, "Efectivo", "Adelanto", null, f.UsuarioId));
    }),
    ("Anulación conserva historial y restituye saldo", async f => {
        await f.Pagos.RegistrarAsync(f.PedidoId, 30, "Efectivo", "Adelanto", null, f.UsuarioId);
        var id = (await f.Db.Pagos.SingleAsync()).Id;
        await Rechaza(() => f.Pagos.AnularAsync(id, f.PedidoId, "", f.UsuarioId));
        await f.Pagos.AnularAsync(id, f.PedidoId, "Registro duplicado", f.UsuarioId);
        var pago = await f.Db.Pagos.SingleAsync();
        Igual(true, pago.Anulado); Igual(f.UsuarioId, pago.AnuladoPorId!.Value);
        Igual(0m, (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Adelanto);
        Igual(100m, new CotizacionService().CalcularSaldoPendiente(100, [pago]));
        await Rechaza(() => f.Pagos.AnularAsync(id, f.PedidoId, "Otra vez", f.UsuarioId));
    }),
    ("Entrega parcial y total respetan cantidades", async f => {
        await f.Entregas.RegistrarAsync(f.Entrega(4), f.UsuarioId);
        await f.Entregas.RegistrarAsync(f.Entrega(6), f.UsuarioId);
        Igual(10, await f.Db.DetallesEntrega.SumAsync(d => d.Cantidad));
        await Rechaza(() => f.Entregas.RegistrarAsync(f.Entrega(1), f.UsuarioId));
    }),
    ("Rechaza entrega vacía, negativa y sobreentrega", async f => {
        foreach (var cantidad in new[] { 0, -1, 11 }) await Rechaza(() => f.Entregas.RegistrarAsync(f.Entrega(cantidad), f.UsuarioId));
        Igual(0, await f.Db.Entregas.CountAsync());
    }),
    ("Rechaza prendas ajenas y líneas duplicadas", async f => {
        var modelo = f.Entrega(1); modelo.Lineas[0].DetallePedidoId = int.MaxValue;
        await Rechaza(() => f.Entregas.RegistrarAsync(modelo, f.UsuarioId));
        modelo = f.Entrega(1); modelo.Lineas.Add(new() { DetallePedidoId = f.DetalleId, Cantidad = 1 });
        await Rechaza(() => f.Entregas.RegistrarAsync(modelo, f.UsuarioId));
    }),
    ("Entrega exige receptor y observación de disconformidad", async f => {
        var modelo = f.Entrega(1); modelo.RecibidoPor = " ";
        await Rechaza(() => f.Entregas.RegistrarAsync(modelo, f.UsuarioId));
        modelo = f.Entrega(1); modelo.Conformidad = false;
        await Rechaza(() => f.Entregas.RegistrarAsync(modelo, f.UsuarioId));
    }),
    ("No entrega antes de estar listo", async f => {
        (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Estado = EstadosPedido.EnProduccion; await f.Db.SaveChangesAsync();
        await Rechaza(() => f.Entregas.RegistrarAsync(f.Entrega(1), f.UsuarioId));
    }),
    ("Cierre exige cantidades completas, pago y conformidad", async f => {
        await Rechaza(() => f.Entregas.CerrarAsync(f.PedidoId));
        var modelo = f.Entrega(10); modelo.Conformidad = false; modelo.Observaciones = "Pendiente revisión";
        await f.Entregas.RegistrarAsync(modelo, f.UsuarioId);
        await Rechaza(() => f.Entregas.CerrarAsync(f.PedidoId));
        await f.Entregas.ConfirmarConformidadAsync((await f.Db.Entregas.SingleAsync()).Id, f.PedidoId);
        await Rechaza(() => f.Entregas.CerrarAsync(f.PedidoId));
        await f.Pagos.RegistrarAsync(f.PedidoId, 100, "Efectivo", "Abono", null, f.UsuarioId);
        await f.Entregas.CerrarAsync(f.PedidoId);
        Igual(EstadosPedido.Entregado, (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Estado);
        var pagoId = (await f.Db.Pagos.SingleAsync()).Id;
        await Rechaza(() => f.Pagos.AnularAsync(pagoId, f.PedidoId, "Error", f.UsuarioId));
    }),
    ("Bitácora identifica entidad, registro y usuario", async f => {
        await f.Pagos.RegistrarAsync(f.PedidoId, 10, "Efectivo", "Adelanto", null, f.UsuarioId);
        var pago = await f.Db.Pagos.SingleAsync();
        var log = await f.Db.Bitacoras.SingleAsync(b => b.Entidad == "Pago");
        Igual(pago.Id.ToString(), log.RegistroId!); Igual(f.UsuarioId, log.IdUsuario!.Value);
        Igual("tester", log.UsuarioNombre!); Igual("Crear", log.Accion);
    }),
    ("Bitácora omite hash de contraseña", async f => {
        var usuario = (await f.Db.Usuarios.FindAsync(f.UsuarioId))!;
        usuario.PasswordHash = "secreto-no-debe-aparecer"; await f.Db.SaveChangesAsync();
        var log = await f.Db.Bitacoras.SingleAsync(b => b.Entidad == "Usuario");
        Igual(false, (log.CamposModificados ?? "").Contains("Password"));
        Igual(false, (log.Descripcion ?? "").Contains(usuario.PasswordHash));
    }),
    ("Fallo de auditoría revierte el pago y su saldo", async f => {
        f.Interceptor.FallarAuditoria = true;
        try { await f.Pagos.RegistrarAsync(f.PedidoId, 20, "Efectivo", "Adelanto", null, f.UsuarioId); throw new Exception("Debió fallar la escritura"); }
        catch (DbUpdateException) { }
        f.Interceptor.FallarAuditoria = false; f.Db.ChangeTracker.Clear();
        Igual(0, await f.Db.Pagos.CountAsync()); Igual(0m, (await f.Db.Pedidos.FindAsync(f.PedidoId))!.Adelanto);
    }),
    ("Reportes vacíos con filtro no coincidente", async f => {
        foreach (var tipo in ReporteService.Tipos) {
            var m = new ReporteViewModel { Tipo = tipo, Buscar = "inexistente-12345" };
            await new ReporteService(f.Db).GenerarAsync(m); Igual(0, m.Filas.Count);
        }
    }),
    ("Reporte de saldos excluye pagos anulados", async f => {
        await f.Pagos.RegistrarAsync(f.PedidoId, 40, "Efectivo", "Adelanto", null, f.UsuarioId);
        await f.Pagos.AnularAsync((await f.Db.Pagos.SingleAsync()).Id, f.PedidoId, "Error", f.UsuarioId);
        var m = new ReporteViewModel { Tipo = "Pagos y saldos" }; await new ReporteService(f.Db).GenerarAsync(m);
        Igual(1, m.Filas.Count); Igual(100m.ToString("0.00"), m.Filas[0][5]);
    }),
    ("Reportes validan fechas y tipo", async f => {
        await Rechaza(() => new ReporteService(f.Db).GenerarAsync(new() { Tipo = "Otro" }));
        await Rechaza(() => new ReporteService(f.Db).GenerarAsync(new() { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(-1) }));
    }),
    ("Filtros de estado y fecha de pedidos", async f => {
        var m = new ReporteViewModel { Estado = EstadosPedido.ListoParaEntrega, Desde = DateTime.Today.AddDays(-1), Hasta = DateTime.Today.AddDays(1) };
        await new ReporteService(f.Db).GenerarAsync(m); Igual(1, m.Filas.Count);
        m.Estado = EstadosPedido.Cancelado; await new ReporteService(f.Db).GenerarAsync(m); Igual(0, m.Filas.Count);
    })
};
var fallos = 0;
foreach (var prueba in pruebas)
{
    try { await using var fixture = await Fixture.CrearAsync(); await prueba.Ejecutar(fixture); Console.WriteLine("OK  " + prueba.Nombre); }
    catch (Exception ex) { fallos++; Console.WriteLine("ERROR " + prueba.Nombre + "\n" + ex); }
}
Console.WriteLine($"{pruebas.Count - fallos}/{pruebas.Count} pruebas correctas. SQLite no verifica los bloqueos específicos de SQL Server.");
return fallos == 0 ? 0 : 1;

static void Igual<T>(T esperado, T actual) { if (!EqualityComparer<T>.Default.Equals(esperado, actual)) throw new Exception($"Esperado: {esperado}; obtenido: {actual}"); }
static async Task Rechaza(Func<Task> accion) { try { await accion(); } catch (InvalidOperationException) { return; } throw new Exception("La operación debió rechazarse."); }

sealed class Fixture : IAsyncDisposable
{
    private SqliteConnection conexion = null!;
    public YarelyDbContext Db { get; private set; } = null!;
    public AdaptadorSqlite Interceptor { get; } = new();
    public IPagoService Pagos => new PagoService(Db);
    public IEntregaService Entregas => new EntregaService(Db);
    public int PedidoId { get; private set; }
    public int DetalleId { get; private set; }
    public int UsuarioId { get; private set; }
    public EntregaViewModel Entrega(int cantidad) => new() { PedidoId = PedidoId, RecibidoPor = "Cliente de prueba", Conformidad = true,
        Lineas = [new() { DetallePedidoId = DetalleId, Cantidad = cantidad }] };
    public static async Task<Fixture> CrearAsync()
    {
        var f = new Fixture(); f.conexion = new SqliteConnection("Data Source=:memory:"); await f.conexion.OpenAsync();
        f.conexion.CreateFunction("LEN", (string s) => s.Length);
        var http = new ContextoPrueba { HttpContext = new DefaultHttpContext() };
        f.Db = new YarelyDbContext(new DbContextOptionsBuilder<YarelyDbContext>().UseSqlite(f.conexion).AddInterceptors(f.Interceptor).Options, http);
        await f.Db.Database.EnsureCreatedAsync();
        var usuario = new Usuario { NombreCompleto = "Prueba", NombreUsuario = "tester", PasswordHash = "hash-prueba", IdRol = RolIds.Administrador };
        var pedido = new Pedido { Cliente = new Cliente { Nombre = "Cliente de prueba", Documento = "TEST", Tipo = "Persona" },
            Estado = EstadosPedido.ListoParaEntrega, Total = 100, FechaEntrega = DateTime.Today.AddDays(2) };
        var detalle = new DetallePedido { Pedido = pedido, Cantidad = 10, PrecioUnitario = 10, Subtotal = 100,
            Prenda = new Prenda { Nombre = "Polo", PrecioBase = 10, CategoriaPrenda = new CategoriaPrenda { Nombre = "Ropa" } },
            Talla = new Talla { Codigo = "M" }, Color = new Color { Nombre = "Azul" } };
        f.Db.AddRange(usuario, detalle); await f.Db.SaveChangesAsync();
        f.UsuarioId = usuario.IdUsuario; f.PedidoId = pedido.Id; f.DetalleId = detalle.Id;
        http.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()), new Claim(ClaimTypes.Name, "tester"), new Claim(ClaimTypes.Role, "Administrador")], "Pruebas"));
        return f;
    }
    public async ValueTask DisposeAsync() { await Db.DisposeAsync(); await conexion.DisposeAsync(); }
}

// Adaptación exclusivamente para pruebas. Los bloqueos UPDLOCK/HOLDLOCK se validan aparte en SQL Server.
sealed class AdaptadorSqlite : DbCommandInterceptor
{
    public bool FallarAuditoria { get; set; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        command.CommandText = command.CommandText.Replace(" WITH (UPDLOCK, HOLDLOCK)", "");
        if (FallarAuditoria && command.CommandText.Contains("INSERT INTO \"Bitacoras\"")) throw new InvalidOperationException("Fallo de auditoría simulado");
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}


sealed class ContextoPrueba : IHttpContextAccessor { public HttpContext? HttpContext { get; set; } }
