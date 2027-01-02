using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Una sola pantalla: la lista y la ficha del elegido, que se edita en el lugar.
// El alta es un modal, así que todo vuelve siempre al Index.
[Authorize(Roles = DbSeeder.RolCocina)]
public class IngredientesController : Controller
{
    private readonly IIngredienteService _ingredientes;
    private readonly UserManager<ApplicationUser> _userManager;

    public IngredientesController(
        IIngredienteService ingredientes,
        UserManager<ApplicationUser> userManager)
    {
        _ingredientes = ingredientes;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? busqueda, int? id)
    {
        return View(await ArmarPaginaAsync(busqueda, id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(IngredienteFormViewModel modelo, string? busqueda)
    {
        if (!ModelState.IsValid)
        {
            // Vuelve la pantalla completa con el modal abierto y los errores
            var vista = await ArmarPaginaAsync(busqueda, null);
            vista.Nuevo = modelo;
            vista.ModalAbierto = "modalCrear";
            return View(nameof(Index), vista);
        }

        var idNuevo = await _ingredientes.CrearAsync(modelo, _userManager.GetUserId(User)!);
        TempData["Exito"] = $"Ingrediente {modelo.Descripcion.Trim()} creado.";
        return RedirectToAction(nameof(Index), new { id = idNuevo });
    }

    // El prefijo separa este formulario del de alta: los dos modales viven en
    // la misma página y, sin prefijo, un error de uno se pinta en el otro
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        [Bind(Prefix = "Datos")] IngredienteFormViewModel modelo, string? busqueda)
    {
        if (ModelState.IsValid)
        {
            var motivo = await _ingredientes.ValidarCambioDeUnidadAsync(modelo.IdIngrediente, modelo.IdUnidad!.Value);
            if (motivo is not null)
                ModelState.AddModelError("Datos.IdUnidad", motivo);
        }

        if (!ModelState.IsValid)
        {
            var vista = await ArmarPaginaAsync(busqueda, modelo.IdIngrediente);
            if (vista.Seleccionado is not null)
                vista.Seleccionado.Datos = modelo;
            return View(nameof(Index), vista);
        }

        if (!await _ingredientes.EditarAsync(modelo))
            return NotFound();

        TempData["Exito"] = $"Ingrediente {modelo.Descripcion.Trim()} actualizado.";
        return RedirectToAction(nameof(Index), new { busqueda, id = modelo.IdIngrediente });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, string? busqueda)
    {
        // Borrarlo se llevaría los artículos que cargó administración
        var error = await _ingredientes.TieneArticulosAsync(id)
            ? "No se puede eliminar: tiene artículos cargados. Pedíselo a administración."
            : await _ingredientes.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Ingrediente eliminado.";
        else
            TempData["Error"] = error;

        // Si se eliminó, la selección deja de existir y cae en el primero
        return RedirectToAction(nameof(Index), new { busqueda, id = error is null ? null : (int?)id });
    }

    // ================= Auxiliares =================

    /// <summary>
    /// La lista filtrada más la ficha del elegido. Si el id no está en la
    /// lista —porque se filtró o se acaba de eliminar— cae en el primero.
    /// </summary>
    private async Task<IngredientesPaginaViewModel> ArmarPaginaAsync(string? busqueda, int? id)
    {
        var lista = await _ingredientes.ListarAsync(busqueda, soloDeRecetas: true);

        // El primero que se ve: bodega antes que cámara, y por proveedor como en la lista
        var elegido = id.HasValue && lista.Any(i => i.IdIngrediente == id.Value)
            ? id.Value
            : lista.OrderBy(i => i.Deposito).ThenBy(i => i.Proveedor ?? (Proveedor)99)
                .FirstOrDefault()?.IdIngrediente;

        var vista = new IngredientesPaginaViewModel
        {
            Busqueda = busqueda,
            Lista = lista,
            Nuevo = new IngredienteFormViewModel { Codigo = await _ingredientes.GenerarCodigoAsync() }
        };

        if (elegido.HasValue)
            vista.Seleccionado = await _ingredientes.ObtenerDetalleAsync(elegido.Value);

        ViewBag.Unidades = await _ingredientes.ListarUnidadesAsync();
        return vista;
    }
}
