using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IMenuDelDiaService _menuDelDia;

    public HomeController(IMenuDelDiaService menuDelDia)
    {
        _menuDelDia = menuDelDia;
    }

    public async Task<IActionResult> Index()
    {
        // El bodeguero trabaja en su pantalla de entregas
        if (User.IsInRole(DbSeeder.RolBodeguero))
            return RedirectToAction("Index", "Bodega");

        // Administración todavía no tiene un inicio propio: entra al stock
        if (User.IsInRole(DbSeeder.RolAdmin))
            return RedirectToAction("Index", "Stock");

        // Una cuenta sin rol no tiene ninguna pantalla
        if (!User.IsInRole(DbSeeder.RolCocina))
            return Forbid();

        return View(await _menuDelDia.ObtenerHoyAsync());
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(ErrorViewModel.Para(
            StatusCodes.Status500InternalServerError,
            Activity.Current?.Id ?? HttpContext.TraceIdentifier));
    }

    /// <summary>
    /// Página para las respuestas sin contenido (un 404 por una dirección que no existe o
    /// por un registro que no está, un 400 por un formulario vencido). Sin esto el
    /// navegador mostraba una hoja en blanco.
    /// </summary>
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Estado(int id)
    {
        return View(nameof(Error), ErrorViewModel.Para(id));
    }
}
