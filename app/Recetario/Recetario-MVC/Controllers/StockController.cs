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

    /// <summary>Vuelve al conteo con lo que ya se había cargado y un aviso de qué pasó.</summary>
    private async Task<IActionResult> VolverAContar(InventarioViewModel modelo, string aviso)
    {
        var inventario = await _stock.ObtenerInventarioAsync(modelo.Deposito);
        var cargados = modelo.Ingredientes
            .GroupBy(i => i.IdIngrediente)
            .ToDictionary(g => g.Key, g => g.First().Contado);

        foreach (var item in inventario.Ingredientes)
            item.Contado = cargados.GetValueOrDefault(item.IdIngrediente);

        ViewData["Aviso"] = aviso;
        ModelState.Clear();
        return View(nameof(Inventario), inventario);
    }

    /// <summary>Confirma el inventario: cada cantidad distinta a la del sistema genera un ajuste.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Inventario(InventarioViewModel modelo)
    {
        // Un número mal escrito o negativo se corrige: ignorarlo dejaría el ingrediente sin contar
        if (!ModelState.IsValid || modelo.Ingredientes.Any(i => i.Contado < 0))
            return await VolverAContar(modelo, "Revisá las cantidades: alguna no es un número válido.");

        var revision = await _stock.RevisarInventarioAsync(modelo.Deposito, modelo.Ingredientes);

        if (revision.Ingredientes.Count == 0)
            return await VolverAContar(modelo, "No cargaste ninguna cantidad.");

        // Si hubo una entrega o un movimiento mientras se contaba, las diferencias que se vieron ya no son esas
        if (revision.ElStockCambio(modelo.Ingredientes))
            return await VolverAContar(modelo,
                "El stock cambió mientras contabas. Revisá las diferencias de nuevo antes de finalizar.");

        var ajustados = await _stock.GuardarInventarioAsync(
            modelo.Deposito, modelo.Ingredientes, _userManager.GetUserId(User)!);

        if (ajustados is null)
            return await VolverAContar(modelo,
                "El stock cambió mientras se guardaba el inventario y no se guardó ningún ajuste. " +
                "Revisá las cantidades y finalizá de nuevo.");

        TempData["Exito"] = ajustados switch
        {
            0 => "Inventario guardado: todo coincide con el sistema.",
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
