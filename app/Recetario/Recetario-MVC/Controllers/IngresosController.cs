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
    private const int RenglonesIniciales = 3;

    private readonly IIngresoService _ingresos;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public IngresosController(IIngresoService ingresos, UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _ingresos = ingresos;
        _userManager = userManager;
        _reloj = reloj;
    }

    /// <param name="semana">Cualquier fecha de la semana que se quiere ver; sin ella, la de hoy.</param>
    public async Task<IActionResult> Index(DateOnly? semana)
    {
        var hoy = _reloj.Hoy();
        var formulario = new IngresoFormViewModel { Fecha = hoy, Proveedor = NombreProveedor.DelDia(hoy) };
        return View(await SemanaAsync(semana, formulario, abrirFormulario: false));
    }

    /// <summary>El papel en blanco ya es parte de Ingresos (una ventana): acá solo queda el enlace viejo.</summary>
    [HttpGet]
    public IActionResult Nuevo() => RedirectToAction(nameof(Index));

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
                // Vuelve a la semana del ingreso recién cargado, para verlo
                return RedirectToAction(nameof(Index), new { semana = modelo.Fecha?.ToString("yyyy-MM-dd") });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        // Vuelve con la ventana abierta y lo que ya se había escrito
        return View(nameof(Index), await SemanaAsync(modelo.Fecha, modelo, abrirFormulario: true));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, DateOnly? semana)
    {
        var error = await _ingresos.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Ingreso eliminado.";
        else
            TempData["Error"] = error;

        // Vuelve a la semana donde estaba
        return RedirectToAction(nameof(Index), new { semana = semana?.ToString("yyyy-MM-dd") });
    }

    private async Task<IngresosSemanaViewModel> SemanaAsync(DateOnly? semana, IngresoFormViewModel formulario, bool abrirFormulario)
    {
        var hoy = _reloj.Hoy();
        var lunes = SemanaDeIngresos.LunesDe(semana, hoy);

        while (formulario.Renglones.Count < RenglonesIniciales)
            formulario.Renglones.Add(new IngresoRenglon());

        return new IngresosSemanaViewModel
        {
            Lunes = lunes,
            Hoy = hoy,
            Ingresos = await _ingresos.ListarAsync(lunes, lunes.AddDays(6)),
            Formulario = formulario,
            Ingredientes = await _ingresos.ListarIngredientesAsync(),
            AbrirFormulario = abrirFormulario
        };
    }
}
