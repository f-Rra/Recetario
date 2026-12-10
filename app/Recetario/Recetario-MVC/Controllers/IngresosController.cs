using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

/// <summary>Cargar lo que se espera recibir: el papel del día, que hoy arma el administrativo.</summary>
[Authorize(Roles = DbSeeder.RolAdmin)]
public class IngresosController : Controller
{
    // Los renglones en blanco con que arranca el formulario
    private const int RenglonesIniciales = 6;

    private readonly IIngresoService _ingresos;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public IngresosController(IIngresoService ingresos, UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _ingresos = ingresos;
        _userManager = userManager;
        _reloj = reloj;
    }

    public async Task<IActionResult> Index() => View(await _ingresos.ListarAsync());

    [HttpGet]
    public async Task<IActionResult> Nuevo()
    {
        var hoy = _reloj.Hoy();
        return await FormularioAsync(new IngresoFormViewModel { Fecha = hoy, Rubro = NombreRubro.DelDia(hoy) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Nuevo(IngresoFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var error = await _ingresos.CrearAsync(modelo, _userManager.GetUserId(User)!);
            if (error is null)
            {
                TempData["Exito"] = "Ingreso cargado.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        // Vuelve con lo que ya se había escrito
        return await FormularioAsync(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var error = await _ingresos.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Ingreso eliminado.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormularioAsync(IngresoFormViewModel modelo)
    {
        while (modelo.Renglones.Count < RenglonesIniciales)
            modelo.Renglones.Add(new IngresoRenglon());

        ViewData["Ingredientes"] = await _ingresos.ListarIngredientesAsync();
        ViewData["Hoy"] = _reloj.Hoy();
        return View(nameof(Nuevo), modelo);
    }
}
