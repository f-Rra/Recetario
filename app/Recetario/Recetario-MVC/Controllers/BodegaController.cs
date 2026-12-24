using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.Services.Pdf;

namespace RecetarioMVC.Controllers;

/// <summary>
/// Las pantallas del bodeguero, pensadas para el celular: entregar las comandas pendientes,
/// y controlar la mercadería que llega. Es lo único que el rol Bodeguero puede abrir.
/// </summary>
[Authorize(Roles = DbSeeder.AdminYBodeguero)]
public class BodegaController : Controller
{
    private readonly IEntregaService _entregas;
    private readonly IIngresoService _ingresos;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public BodegaController(
        IEntregaService entregas, IIngresoService ingresos, UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _reloj = reloj;
        _entregas = entregas;
        _ingresos = ingresos;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int? id)
    {
        ViewData["Abierto"] = id;
        return View(await _entregas.ObtenerPendientesAsync());
    }

    /// <summary>Lo pendiente en una hoja para imprimir, por si el celular no está a mano.</summary>
    public async Task<IActionResult> Hoja()
    {
        var pendientes = (await _entregas.ObtenerPendientesAsync()).Pendientes;

        if (pendientes.Count == 0)
        {
            TempData["Error"] = "No hay comandas pendientes para imprimir.";
            return RedirectToAction(nameof(Index));
        }

        var ahora = _reloj.Ahora();
        var pdf = BodegaPdf.Generar(BodegaPdf.Armar(pendientes), ahora);
        return File(pdf, "application/pdf", $"bodega-{ahora:yyyyMMdd-HHmm}.pdf");
    }

    public async Task<IActionResult> Recepcion(int? id)
    {
        ViewData["Abierto"] = id;
        ViewData["Hoy"] = _reloj.Hoy();

        var pendientes = await _ingresos.ListarPorRecibirAsync();
        return View(pendientes.Concat(await _ingresos.ListarRecibidosHoyAsync()).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recibir(int id, Dictionary<int, decimal> recibido)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá las cantidades: usá coma para los decimales (1,5).";
            return RedirectToAction(nameof(Recepcion), new { id });
        }

        var error = await _ingresos.RecibirAsync(id, _userManager.GetUserId(User)!, recibido);

        if (error is null)
        {
            TempData["Exito"] = "Mercadería ingresada al stock.";
            return RedirectToAction(nameof(Recepcion));
        }

        TempData["Error"] = error;
        return RedirectToAction(nameof(Recepcion), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Entregar(int id, Dictionary<int, decimal>? entregado)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá las cantidades: usá coma para los decimales (1,5).";
            return RedirectToAction(nameof(Index), new { id });
        }

        var resultado = await _entregas.EntregarAsync(id, _userManager.GetUserId(User)!, entregado);

        if (resultado.Faltantes.Count > 0)
            TempData["Error"] = "No hay stock suficiente: " +
                string.Join(" ", resultado.Faltantes.Select(f => f.Descripcion));
        else if (resultado.Error is not null)
            TempData["Error"] = resultado.Error;
        else
            TempData["Exito"] = "Entrega registrada.";

        // Si no se pudo, vuelve a la misma receta; si salió bien, abre la que sigue
        return RedirectToAction(nameof(Index), new { id = TempData.Peek("Error") is null ? (int?)null : id });
    }
}
