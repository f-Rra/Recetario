using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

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

    public async Task<IActionResult> Index(DateOnly? fecha, int? id)
    {
        ViewData["Hoy"] = _reloj.Hoy();
        ViewData["Comanda"] = id;
        return View(await _servicio.ObtenerDiaAsync(fecha ?? _reloj.Hoy()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anotar(DateOnly fecha, int id, Dictionary<int, int?> sobrantes)
    {
        var error = await _servicio.AnotarAsync(fecha, sobrantes);
        // Si se guardó, el renglón ya lo muestra: se pasa al próximo plato que falta
        var siguiente = id;
        if (error is null)
            siguiente = Siguiente((await _servicio.ObtenerDiaAsync(fecha)).Comandas, id);
        else
            TempData["Error"] = error;

        // La fecha va como año-mes-día: "07/12" se lee distinto según quién la interprete
        return RedirectToAction(nameof(Index), new { fecha = fecha.ToString("yyyy-MM-dd"), id = siguiente });
    }

    /// <summary>El primero sin anotar después del que se anotó, dando la vuelta; si no falta ninguno, el mismo.</summary>
    private static int Siguiente(List<ServicioComandaItem> comandas, int anotada)
    {
        var desde = comandas.FindIndex(c => c.IdComanda == anotada) + 1;
        return comandas.Skip(desde).Concat(comandas.Take(desde))
            .FirstOrDefault(c => c.Sobrantes is null)?.IdComanda ?? anotada;
    }
}
