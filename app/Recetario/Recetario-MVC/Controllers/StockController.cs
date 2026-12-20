using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.Services.Excel;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Consulta para Admin y Cocina; registrar movimientos sigue siendo de Admin. El bodeguero no entra
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class StockController : Controller
{
    private readonly IStockService _stock;
    private readonly IIngredienteService _ingredientes;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _reloj;

    public StockController(
        IStockService stock,
        IIngredienteService ingredientes,
        UserManager<ApplicationUser> userManager,
        TimeProvider reloj)
    {
        _stock = stock;
        _ingredientes = ingredientes;
        _userManager = userManager;
        _reloj = reloj;
    }

    public async Task<IActionResult> Index(string? busqueda, string? estado)
    {
        var ingredientes = await _ingredientes.ListarAsync(busqueda);

        var modelo = new StockPaginaViewModel
        {
            Busqueda = busqueda,
            Estado = estado,
            Total = ingredientes.Count,
            Bajos = ingredientes.Count(i => i.Estado == StockEstado.Bajo),
            Criticos = ingredientes.Count(i => i.Estado == StockEstado.Critico),
            // El filtro por estado aplica a los dos depósitos a la vez: lo que
            // interesa es qué hay que reponer, no dónde está guardado
            Lista = string.IsNullOrWhiteSpace(estado)
                ? ingredientes
                : ingredientes.Where(i => i.Estado == estado).ToList()
        };

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> RegistrarMovimiento(MovimientoFormViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Historial));
        }

        var error = await _stock.RegistrarMovimientoAsync(modelo, _userManager.GetUserId(User)!);
        if (error is null)
            TempData["Exito"] = "Movimiento registrado y stock actualizado.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Historial));
    }

    [HttpGet]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Inventario(Deposito deposito = Deposito.Bodega)
    {
        return View(await _stock.ObtenerInventarioAsync(deposito));
    }

    /// <summary>Muestra las diferencias del conteo antes de tocar el stock.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> RevisarInventario(InventarioViewModel modelo)
    {
        // Un número mal escrito o negativo se corrige: ignorarlo dejaría el ingrediente sin contar
        if (!ModelState.IsValid || modelo.Ingredientes.Any(i => i.Contado < 0))
        {
            ViewData["Aviso"] = "Revisá las cantidades: alguna no es un número válido.";
            return await VolverAContar(modelo);
        }

        var revision = await _stock.RevisarInventarioAsync(modelo.Deposito, modelo.Ingredientes);

        if (revision.Ingredientes.Count == 0)
        {
            ViewData["Aviso"] = "No cargaste ninguna cantidad.";
            return await VolverAContar(modelo);
        }

        return View(revision);
    }

    /// <summary>
    /// Lo que se ve en pantalla en una planilla: todo el depósito, con lo contado hasta ahora.
    /// No guarda ni ajusta nada.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> ExportarInventario(InventarioViewModel modelo)
    {
        var inventario = await _stock.ObtenerInventarioAsync(modelo.Deposito);
        var cargados = modelo.Ingredientes.Where(i => i.Contado is >= 0)
            .ToDictionary(i => i.IdIngrediente, i => i.Contado);
        foreach (var item in inventario.Ingredientes)
            item.Contado = cargados.GetValueOrDefault(item.IdIngrediente);

        var fecha = _reloj.Hoy();
        var deposito = modelo.Deposito == Deposito.Camara ? "camara" : "bodega";

        return File(InventarioExcel.Generar(inventario, fecha), InventarioExcel.TipoDeContenido,
            $"inventario-{deposito}-{fecha:yyyy-MM-dd}.xlsx");
    }

    /// <summary>La hoja para contar a mano: a ciegas, sin lo que dice el sistema.</summary>
    [HttpGet]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> PlanillaInventario(Deposito deposito = Deposito.Bodega)
    {
        var inventario = await _stock.ObtenerInventarioAsync(deposito);
        var pdf = InventarioPdf.Generar(inventario, _reloj.Ahora());
        var nombre = deposito == Deposito.Camara ? "camara" : "bodega";

        return File(pdf, "application/pdf", $"planilla-inventario-{nombre}-{_reloj.Hoy():yyyy-MM-dd}.pdf");
    }

    /// <summary>Vuelve al conteo con lo que ya se había cargado.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public Task<IActionResult> CorregirInventario(InventarioViewModel modelo) => VolverAContar(modelo);

    private async Task<IActionResult> VolverAContar(InventarioViewModel modelo)
    {
        var inventario = await _stock.ObtenerInventarioAsync(modelo.Deposito);
        var cargados = modelo.Ingredientes.ToDictionary(i => i.IdIngrediente, i => i.Contado);

        foreach (var item in inventario.Ingredientes)
            item.Contado = cargados.GetValueOrDefault(item.IdIngrediente);

        return View(nameof(Inventario), inventario);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Inventario(InventarioViewModel modelo)
    {
        // Si hubo una entrega entre la revisión y la confirmación, se muestran las diferencias nuevas
        var revision = await _stock.RevisarInventarioAsync(modelo.Deposito, modelo.Ingredientes);
        if (revision.ElStockCambio(modelo.Ingredientes))
        {
            ViewData["Aviso"] = "El stock cambió mientras revisabas. Estas son las diferencias actualizadas.";
            ModelState.Clear();
            return View(nameof(RevisarInventario), revision);
        }

        var ajustados = await _stock.GuardarInventarioAsync(
            modelo.Deposito, modelo.Ingredientes, _userManager.GetUserId(User)!);

        TempData[ajustados > 0 ? "Exito" : "Error"] = ajustados switch
        {
            null => "El stock cambió mientras se guardaba el inventario y no se guardó ningún ajuste. " +
                    "Revisá las cantidades y guardá de nuevo.",
            0 => "No se ajustó nada: las cantidades cargadas coinciden con el sistema.",
            1 => "Inventario guardado: se ajustó 1 ingrediente.",
            _ => $"Inventario guardado: se ajustaron {ajustados} ingredientes."
        };

        return RedirectToAction(nameof(Inventario), new { deposito = modelo.Deposito });
    }

    [HttpGet]
    public async Task<IActionResult> Historial(int? ingrediente, TipoMovimiento? tipo, DateOnly? desde, DateOnly? hasta, int pagina = 1)
    {
        var modelo = new HistorialFiltrosViewModel
        {
            IdIngrediente = ingrediente,
            Tipo = tipo,
            Desde = desde,
            Hasta = hasta,
            Movimientos = await _stock.HistorialAsync(ingrediente, tipo, desde, hasta, pagina)
        };

        var lista = await _ingredientes.ListarAsync(null);
        ViewBag.Lista = lista;
        ViewBag.Ingredientes = lista
            .Select(i => new SelectListItem(i.Descripcion, i.IdIngrediente.ToString(),
                i.IdIngrediente == ingrediente))
            .ToList();

        return View(modelo);
    }
}
