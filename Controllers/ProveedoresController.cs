using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class ProveedoresController : Controller
{
    private readonly YarelyDbContext _db;
    private readonly IAuditoriaService _auditoriaService;

    public ProveedoresController(
        YarelyDbContext db,
        IAuditoriaService auditoriaService)
    {
        _db = db;
        _auditoriaService = auditoriaService;
    }

    public async Task<IActionResult> Index()
    {
        var proveedores = await _db.Proveedores
            .OrderBy(p => p.Nombre)
            .AsNoTracking()
            .ToListAsync();

        return View(proveedores);
    }

    public IActionResult Crear()
    {
        return View(new Proveedor());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Proveedor proveedor)
    {
        if (!ModelState.IsValid)
            return View(proveedor);

        proveedor.Nombre = proveedor.Nombre.Trim();

        proveedor.Ruc = string.IsNullOrWhiteSpace(proveedor.Ruc)
            ? null
            : proveedor.Ruc.Trim();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        if (!string.IsNullOrWhiteSpace(proveedor.Ruc))
        {
            bool existe = await _db.Proveedores
                .AnyAsync(p => p.Ruc == proveedor.Ruc);

            if (existe)
            {
                ModelState.AddModelError(
                    "Ruc",
                    "RUC ya registrado.");

                return View(proveedor);
            }
        }

        proveedor.Activo = true;

        _db.Proveedores.Add(proveedor);

        await _db.SaveChangesAsync();

        await _auditoriaService.RegistrarAsync(
            "CrearProveedor",
            "Proveedores",
            $"Proveedor creado. ID: {proveedor.Id}. " +
            $"Nombre: {proveedor.Nombre}. " +
            "Estado: Activo.");

        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Editar(int id)
    {
        var proveedor = await _db.Proveedores
            .FindAsync(id);

        if (proveedor == null)
            return NotFound();

        return View(proveedor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        Proveedor proveedor)
    {
        if (id != proveedor.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(proveedor);

        proveedor.Nombre = proveedor.Nombre.Trim();

        proveedor.Ruc = string.IsNullOrWhiteSpace(proveedor.Ruc)
            ? null
            : proveedor.Ruc.Trim();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var actual = await _db.Proveedores
            .FindAsync(id);

        if (actual == null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(proveedor.Ruc))
        {
            bool existe = await _db.Proveedores
                .AnyAsync(p =>
                    p.Ruc == proveedor.Ruc &&
                    p.Id != id);

            if (existe)
            {
                ModelState.AddModelError(
                    "Ruc",
                    "RUC ya registrado.");

                return View(proveedor);
            }
        }

        var cambios = new List<string>();

        bool estadoAnterior = actual.Activo;

        if (actual.Nombre != proveedor.Nombre)
            cambios.Add("Nombre");

        if (actual.Ruc != proveedor.Ruc)
            cambios.Add("Ruc");

        if (actual.Contacto != proveedor.Contacto)
            cambios.Add("Contacto");

        if (actual.Telefono != proveedor.Telefono)
            cambios.Add("Telefono");

        if (actual.Correo != proveedor.Correo)
            cambios.Add("Correo");

        if (actual.Direccion != proveedor.Direccion)
            cambios.Add("Direccion");

        actual.Nombre = proveedor.Nombre;
        actual.Ruc = proveedor.Ruc;
        actual.Contacto = proveedor.Contacto;
        actual.Telefono = proveedor.Telefono;
        actual.Correo = proveedor.Correo;
        actual.Direccion = proveedor.Direccion;
        actual.Activo = proveedor.Activo;

        await _db.SaveChangesAsync();

        if (cambios.Count > 0)
        {
            await _auditoriaService.RegistrarAsync(
                "ActualizarProveedor",
                "Proveedores",
                $"Proveedor actualizado. ID: {actual.Id}. " +
                $"Campos modificados: {string.Join(", ", cambios)}.");
        }

        if (estadoAnterior != actual.Activo)
        {
            string accion = actual.Activo
                ? "ReactivarProveedor"
                : "DesactivarProveedor";

            await _auditoriaService.RegistrarAsync(
                accion,
                "Proveedores",
                $"Proveedor ID: {actual.Id}. " +
                $"Estado anterior: {(estadoAnterior ? "Activo" : "Inactivo")}. " +
                $"Estado nuevo: {(actual.Activo ? "Activo" : "Inactivo")}.");
        }

        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var proveedor = await _db.Proveedores
            .FindAsync(id);

        if (proveedor != null && proveedor.Activo)
        {
            proveedor.Activo = false;

            await _db.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "DesactivarProveedor",
                "Proveedores",
                $"Proveedor ID: {proveedor.Id}. " +
                "Estado anterior: Activo. " +
                "Estado nuevo: Inactivo.");
        }

        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }
}