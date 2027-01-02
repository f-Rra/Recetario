using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

/// <summary>Lo que pasó mes a mes: inventarios, ingresos, sobrantes, cambios de menú y consumo.</summary>
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class ReportesController : Controller
{
    private readonly IReporteService _reportes;
    private readonly TimeProvider _reloj;

    public ReportesController(IReporteService reportes, TimeProvider reloj)
    {
        _reportes = reportes;
        _reloj = reloj;
    }

    // Cada uno ve los reportes de su trabajo
    private static readonly TipoReporte[] DeCocina = [TipoReporte.Sobrantes, TipoReporte.Cambios];
    private static readonly TipoReporte[] DeAdministracion = [TipoReporte.Inventarios, TipoReporte.Ingresos, TipoReporte.Consumo];

    // El mes viaja como "2026-12"; si falta o no se entiende, es el actual
    public async Task<IActionResult> Index(TipoReporte tipo, string? mes)
    {
        var pedido = DateOnly.TryParseExact(mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var leido)
            ? leido
            : _reloj.Hoy();

        // Si el pedido no es de los suyos (o no se pidió ninguno), va el primero de su lista
        var disponibles = User.IsInRole(DbSeeder.RolCocina) ? DeCocina : DeAdministracion;
        var reporte = await _reportes.ObtenerAsync(disponibles.Contains(tipo) ? tipo : disponibles[0], pedido);
        reporte.Disponibles = disponibles;
        return View(reporte);
    }
}
