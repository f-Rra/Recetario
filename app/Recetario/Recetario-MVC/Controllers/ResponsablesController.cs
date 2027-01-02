using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Una tarjeta por persona; el alta y la edición van en el dorso de cada una
[Authorize(Roles = DbSeeder.RolCocina)]
public class ResponsablesController : Controller
{
    private readonly IPersonaService _personas;

    public ResponsablesController(IPersonaService personas)
    {
        _personas = personas;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _personas.ListarPorSectorAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PersonaFormViewModel modelo)
    {
        if (!ModelState.IsValid)
            return VolverConError();

        await _personas.CrearAsync(modelo);
        TempData["Exito"] = $"{modelo.Nombre.Trim()} {modelo.Apellido.Trim()} se sumó al equipo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(PersonaFormViewModel modelo)
    {
        if (!ModelState.IsValid)
            return VolverConError();

        if (!await _personas.EditarAsync(modelo))
            return NotFound();

        TempData["Exito"] = "Guardado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var error = await _personas.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Persona eliminada.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index));
    }

    // El navegador ya pide lo obligatorio: acá llega solo lo que se le escape
    private IActionResult VolverConError()
    {
        TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
        return RedirectToAction(nameof(Index));
    }
}
