using ConfeccionesYarely.Data;
using ConfeccionesYarely.Models;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ConfeccionesYarely.Controllers;

[Authorize(Roles = "Administrador,Produccion")]
public class MaterialesController : Controller
{
    private readonly YarelyDbContext _db;
    private readonly IAuditoriaService _auditoriaService;

    public MaterialesController(
        YarelyDbContext db,
        IAuditoriaService auditoriaService)
    {
        _db = db;
        _auditoriaService = auditoriaService;
    }

    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = _db.Materiales.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            consulta = consulta.Where(m =>
                m.Nombre.Contains(buscar) ||
                m.Codigo.Contains(buscar));
        }

        return View(await consulta
            .OrderBy(m => m.Nombre)
            .AsNoTracking()
            .ToListAsync());
    }

    public IActionResult Crear()
    {
        return View(new Material());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Material material)
    {
        if (!ModelState.IsValid)
            return View(material);

        material.Codigo = material.Codigo.Trim();
        material.Nombre = material.Nombre.Trim();

        if (material.StockMinimo < 0 ||
            material.CostoUnitario < 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El stock mínimo y el costo no pueden ser negativos.");

            return View(material);
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        bool existe = await _db.Materiales
            .AnyAsync(m => m.Codigo == material.Codigo);

        if (existe)
        {
            ModelState.AddModelError(
                "Codigo",
                "Código ya registrado.");

            return View(material);
        }

        material.StockActual = 0;
        material.Activo = true;

        _db.Materiales.Add(material);

        await _db.SaveChangesAsync();

        await _auditoriaService.RegistrarAsync(
            "CrearMaterial",
            "Materiales",
            $"Material creado. ID: {material.Id}. " +
            $"Código: {material.Codigo}. " +
            $"Nombre: {material.Nombre}. " +
            $"Estado: Activo.");

        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Editar(int id)
    {
        var material = await _db.Materiales
            .FindAsync(id);

        if (material == null)
            return NotFound();

        return View(material);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        Material material)
    {
        if (id != material.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(material);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var actual = await _db.Materiales
            .FindAsync(id);

        if (actual == null)
            return NotFound();

        material.Codigo = material.Codigo.Trim();
        material.Nombre = material.Nombre.Trim();
        material.StockActual = actual.StockActual;

        if (material.StockMinimo < 0 ||
            material.CostoUnitario < 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El stock mínimo y el costo no pueden ser negativos.");

            return View(material);
        }

        bool codigoDuplicado = await _db.Materiales
            .AnyAsync(m =>
                m.Codigo == material.Codigo &&
                m.Id != id);

        if (codigoDuplicado)
        {
            ModelState.AddModelError(
                "Codigo",
                "Código ya registrado.");

            return View(material);
        }

        var cambios = new List<string>();

        bool estadoAnterior = actual.Activo;

        if (actual.Codigo != material.Codigo)
            cambios.Add("Codigo");

        if (actual.Nombre != material.Nombre)
            cambios.Add("Nombre");

        if (actual.UnidadMedida != material.UnidadMedida)
            cambios.Add("UnidadMedida");

        if (actual.StockMinimo != material.StockMinimo)
            cambios.Add("StockMinimo");

        if (actual.CostoUnitario != material.CostoUnitario)
            cambios.Add("CostoUnitario");

        actual.Codigo = material.Codigo;
        actual.Nombre = material.Nombre;
        actual.UnidadMedida = material.UnidadMedida;
        actual.StockMinimo = material.StockMinimo;
        actual.CostoUnitario = material.CostoUnitario;
        actual.Activo = material.Activo;

        await _db.SaveChangesAsync();

        if (cambios.Count > 0)
        {
            await _auditoriaService.RegistrarAsync(
                "ActualizarMaterial",
                "Materiales",
                $"Material actualizado. ID: {actual.Id}. " +
                $"Código: {actual.Codigo}. " +
                $"Campos modificados: {string.Join(", ", cambios)}.");
        }

        if (estadoAnterior != actual.Activo)
        {
            string accion = actual.Activo
                ? "ReactivarMaterial"
                : "DesactivarMaterial";

            await _auditoriaService.RegistrarAsync(
                accion,
                "Materiales",
                $"Material ID: {actual.Id}. " +
                $"Código: {actual.Codigo}. " +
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

        var material = await _db.Materiales
            .FindAsync(id);

        if (material != null && material.Activo)
        {
            material.Activo = false;

            await _db.SaveChangesAsync();

            await _auditoriaService.RegistrarAsync(
                "DesactivarMaterial",
                "Materiales",
                $"Material ID: {material.Id}. " +
                $"Código: {material.Codigo}. " +
                "Estado anterior: Activo. " +
                "Estado nuevo: Inactivo.");
        }

        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }
}