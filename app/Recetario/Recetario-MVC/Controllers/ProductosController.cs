using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Rubros, lista y ficha en una sola pantalla; todo vuelve al Index con el producto elegido
[Authorize(Roles = DbSeeder.RolAdmin)]
public class ProductosController : Controller
{
    private readonly IProductoService _productos;
    private readonly IIngredienteService _ingredientes;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProductosController(
        IProductoService productos, IIngredienteService ingredientes, UserManager<ApplicationUser> userManager)
    {
        _productos = productos;
        _ingredientes = ingredientes;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? busqueda, int? rubro, int? subrubro, int? id)
    {
        ViewBag.Unidades = await _ingredientes.ListarUnidadesAsync();
        return View(await _productos.ObtenerPaginaAsync(busqueda, rubro, subrubro, id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(ProductoFormViewModel modelo)
    {
        if (!ModelState.IsValid)
            return Volver(null, PrimerError());

        var id = await _productos.CrearAsync(modelo, _userManager.GetUserId(User)!);
        TempData["Exito"] = $"Producto {modelo.Descripcion.Trim()} creado.";
        return Volver(id, null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar([Bind(Prefix = "Datos")] ProductoFormViewModel modelo)
    {
        if (!ModelState.IsValid)
            return Volver(modelo.IdIngrediente, PrimerError());

        var error = await _productos.EditarAsync(modelo);
        if (error is null)
            TempData["Exito"] = $"Producto {modelo.Descripcion.Trim()} actualizado.";
        return Volver(modelo.IdIngrediente, error);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarArticulo(ArticuloFormViewModel modelo)
    {
        if (!ModelState.IsValid)
            return Volver(modelo.IdIngrediente, PrimerError());

        var error = await _productos.GuardarArticuloAsync(modelo);
        if (error is null)
            TempData["Exito"] = "Artículo guardado.";
        return Volver(modelo.IdIngrediente, error);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HacerPrincipal(int idArticulo, int idIngrediente)
    {
        var hecho = await _productos.HacerPrincipalAsync(idArticulo);
        if (hecho)
            TempData["Exito"] = "Ahora es el artículo principal.";
        return Volver(idIngrediente, hecho ? null : "Ese artículo no puede ser el principal.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var error = await _ingredientes.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Producto eliminado.";
        return Volver(error is null ? null : id, error);
    }

    private string PrimerError() => ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;

    private IActionResult Volver(int? id, string? error)
    {
        if (error is not null)
            TempData["Error"] = error;
        return RedirectToAction(nameof(Index), new { id });
    }
}
