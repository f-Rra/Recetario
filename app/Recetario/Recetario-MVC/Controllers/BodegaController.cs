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
/// controlar la mercadería que llega y cerrar los sobrantes de la cocina. Es lo único que el rol Bodeguero puede abrir.
/// </summary>
[Authorize(Roles = DbSeeder.AdminYBodeguero)]
public class BodegaController : Controller
{
    private readonly IEntregaService _entregas;
    private readonly IIngresoService _ingresos;
    private readonly ISobranteService _sobrantes;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public BodegaController(
        IEntregaService entregas, IIngresoService ingresos, ISobranteService sobrantes,
        UserManager<ApplicationUser> userManager, TimeProvider reloj)
    {
        _reloj = reloj;
        _sobrantes = sobrantes;
        _entregas = entregas;
        _ingresos = ingresos;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index() => View(await _entregas.ObtenerPendientesAsync());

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

    public async Task<IActionResult> Recepcion() => View(await _ingresos.ListarPorRecibirAsync());

    public async Task<IActionResult> Sobrantes() => View(await _sobrantes.ListarAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSobrante(int id, CierreSobrante cierre)
    {
        var error = await _sobrantes.CerrarAsync(id, cierre, _userManager.GetUserId(User)!);

        if (error is null)
            TempData["Exito"] = cierre == CierreSobrante.Usado ? "Marcado como usado." : "Marcado como tirado.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Sobrantes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recibir(int id, Dictionary<int, decimal> recibido)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá las cantidades: usá coma para los decimales (1,5).";
            return RedirectToAction(nameof(Recepcion));
        }

        var error = await _ingresos.RecibirAsync(id, _userManager.GetUserId(User)!, recibido);

        if (error is null)
            TempData["Exito"] = "Mercadería ingresada al stock.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Recepcion));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Entregar(int id, Dictionary<int, decimal>? entregado)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá las cantidades: usá coma para los decimales (1,5).";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _entregas.EntregarAsync(id, _userManager.GetUserId(User)!, entregado);

        if (resultado.Faltantes.Count > 0)
            TempData["Error"] = "No hay stock suficiente: " +
                string.Join(" ", resultado.Faltantes.Select(f => f.Descripcion));
        else if (resultado.Error is not null)
            TempData["Error"] = resultado.Error;
        else
            TempData["Exito"] = "Entrega registrada.";

        return RedirectToAction(nameof(Index));
    }
}
