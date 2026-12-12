using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Services;

namespace RecetarioMVC.Controllers;

/// <summary>Lo que sobró de cada plato al terminar el servicio. Lo anotan Admin y cocina.</summary>
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class ServicioController : Controller
{
    private readonly IServicioService _servicio;
    private readonly TimeProvider _reloj;

    public ServicioController(IServicioService servicio, TimeProvider reloj)
    {
        _servicio = servicio;
        _reloj = reloj;
    }

    public async Task<IActionResult> Index(DateOnly? fecha)
    {
        ViewData["Hoy"] = _reloj.Hoy();
        return View(await _servicio.ObtenerDiaAsync(fecha ?? _reloj.Hoy()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anotar(DateOnly fecha, Dictionary<int, int?> sobrantes)
    {
        var error = await _servicio.AnotarAsync(fecha, sobrantes);
        if (error is null)
            TempData["Exito"] = "Anotado.";
        else
            TempData["Error"] = error;

        // La fecha va como año-mes-día: "07/12" se lee distinto según quién la interprete
        return RedirectToAction(nameof(Index), new { fecha = fecha.ToString("yyyy-MM-dd") });
    }
}
