using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private readonly YarelyDbContext _context;
        private readonly IAuditoriaService _auditoriaService;

        public ClientesController(
            YarelyDbContext context,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _auditoriaService = auditoriaService;
        }

        public async Task<IActionResult> Index(string? buscar)
        {
            var query = _context.Clientes
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var filtro = buscar.Trim();

                query = query.Where(c =>
                    c.Nombre.Contains(filtro) ||
                    c.Documento.Contains(filtro) ||
                    (c.Contacto != null &&
                     c.Contacto.Contains(filtro)));
            }

            ViewBag.Buscar = buscar;

            var lista = await query
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            return View(lista);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public IActionResult Create()
        {
            return View(new Cliente
            {
                Activo = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Create(
            [Bind("Tipo,Nombre,Documento,Contacto,Activo")]
            Cliente cliente)
        {
            if (!ModelState.IsValid)
            {
                return View(cliente);
            }

            cliente.Tipo = cliente.Tipo.Trim();
            cliente.Nombre = cliente.Nombre.Trim();
            cliente.Documento = cliente.Documento.Trim();

            cliente.Contacto =
                string.IsNullOrWhiteSpace(cliente.Contacto)
                    ? null
                    : cliente.Contacto.Trim();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                _context.Clientes.Add(cliente);

                await _context.SaveChangesAsync();

                // Registrar creación del cliente
                await _auditoriaService.RegistrarAsync(
                    accion: "CrearCliente",
                    modulo: "Clientes",
                    descripcion:
                        $"Cliente creado. " +
                        $"ID: {cliente.Id}. " +
                        $"Nombre: {cliente.Nombre}. " +
                        $"Tipo: {cliente.Tipo}. " +
                        $"Estado: {(cliente.Activo ? "Activo" : "Inactivo")}.");

                await transaction.CommitAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo registrar el cliente.");

                return View(cliente);
            }
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .FindAsync(id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Tipo,Nombre,Documento,Contacto,Activo")]
            Cliente cliente)
        {
            if (id != cliente.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(cliente);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var existente = await _context.Clientes
                .FindAsync(id);

            if (existente == null)
            {
                return NotFound();
            }

            // Conservar valores anteriores
            string tipoAnterior = existente.Tipo;
            string nombreAnterior = existente.Nombre;
            string documentoAnterior = existente.Documento;
            string? contactoAnterior = existente.Contacto;
            bool estadoAnterior = existente.Activo;

            // Actualizar información
            existente.Tipo = cliente.Tipo.Trim();
            existente.Nombre = cliente.Nombre.Trim();
            existente.Documento = cliente.Documento.Trim();

            existente.Contacto =
                string.IsNullOrWhiteSpace(cliente.Contacto)
                    ? null
                    : cliente.Contacto.Trim();

            existente.Activo = cliente.Activo;

            // Identificar modificaciones
            bool cambioTipo =
                tipoAnterior != existente.Tipo;

            bool cambioNombre =
                nombreAnterior != existente.Nombre;

            bool cambioDocumento =
                documentoAnterior != existente.Documento;

            bool cambioContacto =
                contactoAnterior != existente.Contacto;

            bool cambioEstado =
                estadoAnterior != existente.Activo;

            bool cambioDatos =
                cambioTipo ||
                cambioNombre ||
                cambioDocumento ||
                cambioContacto;

            try
            {
                await _context.SaveChangesAsync();

                // Registrar modificación de datos
                if (cambioDatos)
                {
                    var camposModificados = new List<string>();

                    if (cambioTipo)
                        camposModificados.Add("Tipo");

                    if (cambioNombre)
                        camposModificados.Add("Nombre");

                    if (cambioDocumento)
                        camposModificados.Add("Documento");

                    if (cambioContacto)
                        camposModificados.Add("Contacto");

                    await _auditoriaService.RegistrarAsync(
                        accion: "ActualizarCliente",
                        modulo: "Clientes",
                        descripcion:
                            $"Cliente actualizado. " +
                            $"ID: {existente.Id}. " +
                            $"Campos modificados: " +
                            $"{string.Join(", ", camposModificados)}.");
                }

                // Registrar cambio de estado
                if (cambioEstado)
                {
                    await _auditoriaService.RegistrarAsync(
                        accion: existente.Activo
                            ? "ReactivarCliente"
                            : "DesactivarCliente",

                        modulo: "Clientes",

                        descripcion:
                            $"Estado del cliente modificado. " +
                            $"ID: {existente.Id}. " +
                            $"Estado anterior: " +
                            $"{(estadoAnterior ? "Activo" : "Inactivo")}. " +
                            $"Estado nuevo: " +
                            $"{(existente.Activo ? "Activo" : "Inactivo")}.");
                }

                await transaction.CommitAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo actualizar el cliente.");

                return View(cliente);
            }
        }

        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,RecepcionVentas,Produccion")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var cliente = await _context.Clientes
                .FindAsync(id);

            if (cliente == null)
            {
                return RedirectToAction(nameof(Index));
            }

            // Proteger clientes con historial de pedidos
            bool tienePedidos = await _context.Pedidos
                .AnyAsync(p => p.ClienteId == id);

            if (tienePedidos)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar un cliente con pedidos registrados. Puede desactivarlo desde la edición.");

                return View("Delete", cliente);
            }

            int clienteId = cliente.Id;
            string nombreCliente = cliente.Nombre;

            try
            {
                _context.Clientes.Remove(cliente);

                await _context.SaveChangesAsync();

                // Registrar eliminación del cliente
                await _auditoriaService.RegistrarAsync(
                    accion: "EliminarCliente",
                    modulo: "Clientes",
                    descripcion:
                        $"Cliente eliminado. " +
                        $"ID: {clienteId}. " +
                        $"Nombre: {nombreCliente}.");

                await transaction.CommitAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo eliminar el cliente.");

                return View("Delete", cliente);
            }
        }
    }
}