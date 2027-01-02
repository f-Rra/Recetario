using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Controllers;
using RecetarioMVC.Data;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Cada perfil ve solo los reportes de su trabajo, aunque escriba a mano la dirección de otro
public class ReportesPorRolTests
{
    private sealed class ReportesDeMentira : IReporteService
    {
        public Task<ReporteViewModel> ObtenerAsync(TipoReporte tipo, DateOnly mes) =>
            Task.FromResult(new ReporteViewModel { Tipo = tipo, Mes = mes });
    }

    private static async Task<ReporteViewModel> Pedir(string rol, TipoReporte tipo)
    {
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, rol)], "Test"));
        var controlador = new ReportesController(new ReportesDeMentira(), RelojDePrueba.Cualquiera())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = usuario } }
        };

        var vista = Assert.IsType<ViewResult>(await controlador.Index(tipo, null));
        return Assert.IsType<ReporteViewModel>(vista.Model);
    }

    [Theory]
    [InlineData(DbSeeder.RolCocina, TipoReporte.Inventarios, TipoReporte.Sobrantes)]
    [InlineData(DbSeeder.RolCocina, TipoReporte.Cambios, TipoReporte.Cambios)]
    [InlineData(DbSeeder.RolAdmin, TipoReporte.Sobrantes, TipoReporte.Inventarios)]
    [InlineData(DbSeeder.RolAdmin, TipoReporte.Consumo, TipoReporte.Consumo)]
    public async Task UnReporteAjeno_MuestraElPrimeroDeLosPropios(string rol, TipoReporte pedido, TipoReporte esperado)
    {
        var reporte = await Pedir(rol, pedido);

        Assert.Equal(esperado, reporte.Tipo);
        Assert.Contains(reporte.Tipo, reporte.Disponibles);
    }
}
