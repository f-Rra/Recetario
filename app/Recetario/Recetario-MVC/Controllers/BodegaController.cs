using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Controllers;

/// <summary>
/// La pantalla del bodeguero, pensada para el celular: las comandas confirmadas con lo que hay
/// que entregar, y un botón para registrar la entrega. Es lo único que el rol Bodeguero puede abrir.
/// </summary>
[Authorize(Roles = DbSeeder.AdminYBodeguero)]
public class BodegaController : Controller
{
    private readonly IEntregaService _entregas;
    private readonly UserManager<ApplicationUser> _userManager;

    public BodegaController(IEntregaService entregas, UserManager<ApplicationUser> userManager)
    {
        _entregas = entregas;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index() => View(await _entregas.ObtenerPendientesAsync());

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
