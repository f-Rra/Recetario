using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Controllers;

/// <summary>El menú de la semana, que hoy vive en una planilla. Lo arma quien planifica: Admin y cocina.</summary>
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class MenuController : Controller
{
    private readonly IMenuService _menu;
    private readonly IFaltantesService _faltantes;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public MenuController(IMenuService menu, IFaltantesService faltantes, UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _menu = menu;
        _faltantes = faltantes;
        _userManager = userManager;
        _reloj = reloj;
    }

    public async Task<IActionResult> Index(DateOnly? semana)
    {
        var hoy = _reloj.Hoy();
        // El fin de semana se planifica lo que viene: abre en la semana que empieza el lunes
        var actual = hoy.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? hoy.ProximoDiaHabil() : hoy;

        var modelo = await _menu.ObtenerSemanaAsync(semana ?? actual);

        var faltantes = await _faltantes.CalcularAsync(semana ?? actual);
        foreach (var dia in modelo.Dias)
            foreach (var plato in dia.Platos)
                plato.Falta = faltantes.Afectados.Contains((dia.Fecha, plato.IdReceta));

        ViewData["Hoy"] = hoy;
        ViewData["SemanaActual"] = actual.Lunes();
        return View(modelo);
    }

    // Las fechas van en la dirección como año-mes-día: "07/12" se lee distinto según quién la interprete
    private static string Iso(DateOnly fecha) => fecha.ToString("yyyy-MM-dd");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(DateOnly fecha, FilaMenu fila, int idReceta)
    {
        var error = await _menu.AgregarAsync(fecha, fila, idReceta);
        if (error is not null)
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index), new { semana = Iso(fecha.Lunes()) });
    }

    /// <summary>El formulario para cambiar un plato por otro.</summary>
    public async Task<IActionResult> Reemplazar(int id)
    {
        var plato = await _menu.ObtenerParaReemplazarAsync(id);
        if (plato is null)
            return NotFound();

        return View(plato);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reemplazar(int id, int idRecetaNueva, string? motivo)
    {
        var plato = await _menu.ObtenerParaReemplazarAsync(id);
        if (plato is null)
            return NotFound();

        var error = await _menu.ReemplazarAsync(id, idRecetaNueva, motivo, _userManager.GetUserId(User)!);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Reemplazar), new { id });
        }

        TempData["Exito"] = "Plato cambiado. Quedó en la lista de cambios de la semana.";
        return RedirectToAction(nameof(Cambios), new { semana = Iso(plato.Fecha.Lunes()) });
    }

    /// <summary>Los platos que se cambiaron en la semana, para avisarle a planificación.</summary>
    public async Task<IActionResult> Cambios(DateOnly? semana)
    {
        var hoy = _reloj.Hoy();
        var actual = hoy.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? hoy.ProximoDiaHabil() : hoy;
        return View(await _menu.ObtenerCambiosAsync(semana ?? actual));
    }

    /// <summary>Qué se acaba en la semana si se cocina el menú, según el stock y lo que se espera recibir.</summary>
    public async Task<IActionResult> Faltantes(DateOnly? semana)
    {
        var hoy = _reloj.Hoy();
        var actual = hoy.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? hoy.ProximoDiaHabil() : hoy;

        ViewData["Hoy"] = hoy;
        return View(await _faltantes.CalcularAsync(semana ?? actual));
    }

    /// <summary>Pasa las recetas del día a la comandera, para revisarlas y generar la comanda.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArmarComanda(DateOnly fecha)
    {
        var armado = await _menu.ArmarComandaAsync(fecha);

        if (armado.Carrito is null)
        {
            TempData["Error"] = armado.Error;
            return RedirectToAction(nameof(Index), new { semana = Iso(fecha.Lunes()) });
        }

        // Reemplaza lo que hubiera en la comandera: se arma desde el menú
        CarritoSesion.Guardar(HttpContext.Session, armado.Carrito);
        TempData["Exito"] = $"Comanda armada con el menú del {fecha:dddd d/M}. Revisala y generala.";
        return RedirectToAction("Comandera", "Comandas");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quitar(int id, DateOnly semana)
    {
        await _menu.QuitarAsync(id);
        return RedirectToAction(nameof(Index), new { semana = Iso(semana) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Copiar(DateOnly origen, DateOnly semana)
    {
        var error = await _menu.CopiarSemanaAsync(origen, semana);
        if (error is null)
            TempData["Exito"] = "Menú copiado.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index), new { semana = Iso(semana) });
    }
}
