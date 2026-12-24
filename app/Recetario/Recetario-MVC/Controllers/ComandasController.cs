using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

/// <summary>La comanda de cada día: armada desde el menú, se ajusta y se imprime.</summary>
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class ComandasController : Controller
{
    private const string ClavePdf = "ComandasPdf";

    private readonly IComandaDiaService _dia;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public ComandasController(IComandaDiaService dia, UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _dia = dia;
        _userManager = userManager;
        _reloj = reloj;
    }

    /// <summary>Sin fecha abre en mañana (el próximo día hábil), que es lo que se imprime hoy.</summary>
    public async Task<IActionResult> Index(DateOnly? fecha, int? receta)
    {
        var dia = fecha ?? _reloj.Hoy().ProximoDiaHabil();
        ViewData["Receta"] = receta;
        ViewData["HayPdf"] = HttpContext.Session.Get(ClavePdf) is not null;
        return View(await _dia.ObtenerAsync(dia, _userManager.GetUserId(User)!));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Porciones(DateOnly fecha, int id, int receta, int porciones)
    {
        Avisar(ModelState.IsValid
            ? await _dia.CambiarPorcionesAsync(id, porciones)
            : "Las porciones tienen que ser un número entero.");
        return Volver(fecha, receta);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Responsable(DateOnly fecha, int id, int receta, int idPersona)
    {
        Avisar(await _dia.CambiarResponsableAsync(id, idPersona));
        return Volver(fecha, receta);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Modificar(DateOnly fecha, int id, int receta, List<LineaForm> lineas)
    {
        // Una cantidad que no se pudo leer no se interpreta: se pide de nuevo
        var error = ModelState.IsValid
            ? await _dia.ModificarAsync(id, lineas)
            : "Revisá las cantidades: usá coma para los decimales (1,5).";
        Avisar(error, "Cambios guardados para ese día.");
        return Volver(fecha, receta);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cambiar(DateOnly fecha, int id, int receta, int idRecetaNueva, string? motivo)
    {
        var error = await _dia.CambiarRecetaAsync(id, idRecetaNueva, motivo, _userManager.GetUserId(User)!);
        Avisar(error, "Receta cambiada.");
        return Volver(fecha, error is null ? idRecetaNueva : receta);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quitar(DateOnly fecha, int id)
    {
        Avisar(await _dia.QuitarAsync(id, _userManager.GetUserId(User)!), "Receta quitada del día.");
        return Volver(fecha, null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(DateOnly fecha, int idRecetaNueva)
    {
        Avisar(await _dia.AgregarAsync(fecha, idRecetaNueva, _userManager.GetUserId(User)!), "Receta agregada.");
        return Volver(fecha, idRecetaNueva);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Imprimir(DateOnly fecha, bool soloCambios)
    {
        var usuario = await _userManager.GetUserAsync(User);
        var impresion = await _dia.ImprimirAsync(fecha, soloCambios, usuario?.NombreCompleto ?? string.Empty);

        if (impresion.Error is not null)
        {
            TempData["Error"] = impresion.Error;
        }
        else if (impresion.Pdf is not null)
        {
            // Se descarga en el pedido siguiente, así la pantalla ya vuelve con todo marcado como impreso
            HttpContext.Session.Set(ClavePdf, impresion.Pdf);
            TempData["Exito"] = "Comandas listas para imprimir.";
        }

        return Volver(fecha, null);
    }

    [HttpGet]
    public IActionResult DescargarPdf(DateOnly fecha)
    {
        var pdf = HttpContext.Session.Get(ClavePdf);
        if (pdf is null)
            return NotFound();

        HttpContext.Session.Remove(ClavePdf);
        return File(pdf, "application/pdf", $"comandas-{fecha:yyyyMMdd}.pdf");
    }

    private void Avisar(string? error, string? exito = null)
    {
        if (error is not null)
            TempData["Error"] = error;
        else if (exito is not null)
            TempData["Exito"] = exito;
    }

    private RedirectToActionResult Volver(DateOnly fecha, int? receta) =>
        RedirectToAction(nameof(Index), new { fecha = fecha.ToString("yyyy-MM-dd"), receta });
}
