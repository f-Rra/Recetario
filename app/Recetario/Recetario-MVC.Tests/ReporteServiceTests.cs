using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

public class ReporteServiceTests
{
    // El reloj de los tests marca el 28 de diciembre de 2026
    private static readonly DateOnly Diciembre = new(2026, 12, 1);

    public ReporteServiceTests() => CultureInfo.CurrentCulture = new CultureInfo("es-AR");

    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new ApplicationDbContext(opciones);
        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var g = new Unidad { IdUnidad = 2, Nombre = "Gramo", Abreviatura = "g" };
        context.AddRange(
            kg, g,
            new Ingrediente { IdIngrediente = 1, Codigo = "ING001", Descripcion = "Harina 000", IdUnidad = 1, Deposito = Deposito.Bodega, StockActual = 10m },
            new Ingrediente { IdIngrediente = 2, Codigo = "ING002", Descripcion = "Azúcar", IdUnidad = 1, Deposito = Deposito.Bodega, StockActual = 5m },
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" });
        context.SaveChanges();
        return context;
    }

    private static ReporteService Servicio(ApplicationDbContext context) =>
        new(context, RelojDePrueba.EnArgentina(2026, 12, 28, 12, 0));

    private static async Task ContarAsync(ApplicationDbContext context, int dia, decimal harina, decimal azucar)
    {
        var stock = new StockService(context, RelojDePrueba.EnArgentina(2026, 12, dia, 10, 0));
        await stock.GuardarInventarioAsync(Deposito.Bodega,
        [
            new InventarioItem { IdIngrediente = 1, Contado = harina },
            new InventarioItem { IdIngrediente = 2, Contado = azucar }
        ], "u1");
    }

    [Fact]
    public async Task GuardarInventario_AnotaTambienLoQueCoincide()
    {
        using var context = CrearContexto();

        await ContarAsync(context, 7, harina: 8m, azucar: 5m);

        var detalles = await context.InventariosDetalle.OrderBy(d => d.IdIngrediente).ToListAsync();
        Assert.Equal(2, detalles.Count);
        Assert.Equal((10m, 8m), (detalles[0].Sistema, detalles[0].Contado));
        Assert.Equal((5m, 5m), (detalles[1].Sistema, detalles[1].Contado));
    }

    [Fact]
    public async Task Inventarios_CuentaEnCuantosDioDiferenciaYSumaLoQueFalto()
    {
        using var context = CrearContexto();
        await ContarAsync(context, 7, harina: 8m, azucar: 5m);
        await ContarAsync(context, 14, harina: 5m, azucar: 5m);
        await ContarAsync(context, 21, harina: 5m, azucar: 6m);

        var reporte = await Servicio(context).ObtenerAsync(TipoReporte.Inventarios, Diciembre);

        Assert.Equal("1", reporte.Cifra);
        Assert.Equal(
            [
                new FilaReporte("Harina 000", "Bodega", "−5 kg", 100, "2 de 3")
            ],
            reporte.Filas);
    }

    [Fact]
    public async Task Inventarios_SiNingunoSeRepite_LoDice()
    {
        using var context = CrearContexto();
        await ContarAsync(context, 7, harina: 8m, azucar: 5m);
        await ContarAsync(context, 14, harina: 8m, azucar: 6m);

        var reporte = await Servicio(context).ObtenerAsync(TipoReporte.Inventarios, Diciembre);

        Assert.Empty(reporte.Filas);
        Assert.Equal("Ningún ingrediente dio diferencia en 2 o más inventarios de diciembre", reporte.Vacio);
    }

    [Fact]
    public async Task Ingresos_MuestraSoloLoQueLlegoDistinto()
    {
        using var context = CrearContexto();
        context.Ingresos.Add(new Ingreso
        {
            Fecha = new DateOnly(2026, 12, 9),
            Proveedor = Proveedor.Secos,
            UsuarioId = "u1",
            FechaControl = new DateTime(2026, 12, 9, 9, 0, 0),
            Detalles =
            [
                new IngresoDetalle { IdIngrediente = 1, IdUnidad = 1, CantidadEsperada = 20m, CantidadRecibida = 15m },
                new IngresoDetalle { IdIngrediente = 2, IdUnidad = 1, CantidadEsperada = 10m, CantidadRecibida = 10m }
            ]
        });
        context.SaveChanges();

        var reporte = await Servicio(context).ObtenerAsync(TipoReporte.Ingresos, Diciembre);

        var fila = Assert.Single(reporte.Filas);
        Assert.Equal(new FilaReporte("Harina 000", "Secos", "20 kg / 15 kg", 100, "−5 kg"), fila);
    }

    [Fact]
    public async Task Consumo_SumaGramosComoKilosYComparaConElMesAnterior()
    {
        using var context = CrearContexto();
        MovimientoStock Salida(int mes, decimal cantidad, int unidad) => new()
        {
            IdIngrediente = 1, IdUnidad = unidad, Cantidad = cantidad, UsuarioId = "u1",
            Tipo = TipoMovimiento.Salida, Fecha = new DateTime(2026, mes, 10)
        };
        context.MovimientosStock.AddRange(Salida(11, 4m, 1), Salida(12, 4m, 1), Salida(12, 1000m, 2));
        context.SaveChanges();

        var reporte = await Servicio(context).ObtenerAsync(TipoReporte.Consumo, Diciembre);

        Assert.Equal("5 kg", reporte.Cifra);
        Assert.Equal("usados en el mes de lo que se mide por peso, 25 % más que en noviembre", reporte.Texto);
        Assert.Equal(new FilaReporte("Harina 000", "4 kg", "+25 %", 100, "5 kg"), Assert.Single(reporte.Filas));
    }

    [Fact]
    public async Task Cambios_AgrupaPorMotivo()
    {
        using var context = CrearContexto();
        context.Clasificaciones.Add(new Clasificacion { IdClasificacion = 1, Nombre = "Postre" });
        context.Recetas.Add(new Receta { IdReceta = 1, Codigo = "R1", Nombre = "Flan", IdClasificacion = 1 });
        MenuCambio Cambio(int dia, string? motivo) => new()
        {
            Fecha = new DateOnly(2026, 12, dia), Fila = FilaMenu.Postre, IdRecetaAnterior = 1,
            Motivo = motivo, UsuarioId = "u1"
        };
        context.MenuCambios.AddRange(Cambio(1, "Sin huevos"), Cambio(3, "sin huevos "), Cambio(4, null));
        context.SaveChanges();

        var reporte = await Servicio(context).ObtenerAsync(TipoReporte.Cambios, Diciembre);

        Assert.Equal("3", reporte.Cifra);
        Assert.Equal(new FilaReporte("Sin huevos", "Postre", "03/12", 100, "2"), reporte.Filas[0]);
        Assert.Equal("Sin motivo anotado", reporte.Filas[1].Nombre);
    }

    [Theory]
    [InlineData(TipoReporte.Inventarios)]
    [InlineData(TipoReporte.Ingresos)]
    [InlineData(TipoReporte.Sobrantes)]
    [InlineData(TipoReporte.Cambios)]
    [InlineData(TipoReporte.Consumo)]
    public async Task UnMesSinDatos_LoDiceEnLugarDeMostrarUnaTablaVacia(TipoReporte tipo)
    {
        using var context = CrearContexto();

        var reporte = await Servicio(context).ObtenerAsync(tipo, new DateOnly(2027, 5, 1));

        // Un mes que todavía no llegó se muestra como el actual
        Assert.Equal(Diciembre, reporte.Mes);
        Assert.False(reporte.HaySiguiente);
        Assert.Empty(reporte.Filas);
        Assert.Contains("diciembre", reporte.Vacio);
    }
}
