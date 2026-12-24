using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

public class ComandaDiaServiceTests
{
    // El reloj de prueba marca el martes 10/03/2026
    private static readonly DateOnly Manana = new(2026, 3, 11);
    private static readonly DateOnly Ayer = new(2026, 3, 9);

    private const int Carne = 1;      // en el menú; 6 porciones base, 2 kg de peceto y 1 kg de cebolla
    private const int Flan = 2;       // postre fijo, no está en el menú
    private const int Pollo = 3;      // otra receta del plato principal
    private const int Peceto = 1;     // stock 3
    private const int Cebolla = 2;
    private const int Nalga = 3;

    static ComandaDiaServiceTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private static (ApplicationDbContext, ComandaDiaService, EntregaService) Crear()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var context = new ApplicationDbContext(opciones);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var principal = new Clasificacion { IdClasificacion = 1, Nombre = "Plato Principal" };
        var postre = new Clasificacion { IdClasificacion = 2, Nombre = "Postre" };

        Ingrediente Ingrediente(int id, string nombre, decimal stock) => new()
        {
            IdIngrediente = id, Codigo = $"ING00{id}", Descripcion = nombre, IdUnidad = 1, Unidad = kg, StockActual = stock
        };
        Receta Receta(int id, string nombre, Clasificacion sector, bool fija = false) => new()
        {
            IdReceta = id, Codigo = $"REC00{id}", Nombre = nombre, IdClasificacion = sector.IdClasificacion,
            Clasificacion = sector, PorcionesBase = 6, Activo = true, Fija = fija
        };

        context.AddRange(
            kg, principal, postre,
            Ingrediente(Peceto, "Peceto", 3m), Ingrediente(Cebolla, "Cebolla", 50m), Ingrediente(Nalga, "Nalga", 50m),
            Receta(Carne, "Carne al horno", principal), Receta(Flan, "Flan", postre, fija: true),
            Receta(Pollo, "Pollo", principal),
            new Persona { IdPersona = 1, Nombre = "Laura", Apellido = "Gómez", Sectores = [principal] },
            new ApplicationUser { Id = "u1", Nombre = "Cocina", Apellido = "Test", UserName = "cocina" },
            new MenuItem { Fecha = Manana, Fila = FilaMenu.PlatoPrincipal, IdReceta = Carne });

        IngredienteReceta Lleva(int receta, int ingrediente, decimal cantidad) => new()
        {
            IdReceta = receta, IdIngrediente = ingrediente, CantNeta = cantidad, Rendimiento = 100m,
            CantBruta = cantidad, IdUnidad = 1
        };
        context.IngredientesReceta.AddRange(
            Lleva(Carne, Peceto, 2m), Lleva(Carne, Cebolla, 1m), Lleva(Flan, Cebolla, 1m), Lleva(Pollo, Nalga, 3m));
        context.SaveChanges();

        var reloj = RelojDePrueba.Cualquiera();
        var comandas = new ComandaService(context, reloj);
        var entregas = new EntregaService(context, reloj);
        return (context, new ComandaDiaService(context, comandas, entregas, reloj), entregas);
    }

    private static RecetaDelDia Unica(ComandaDiaViewModel dia, int idReceta) =>
        dia.Sectores.SelectMany(s => s.Recetas).Single(r => r.IdReceta == idReceta);

    [Fact]
    public async Task ElDiaSeArmaConElMenuYLasFijasSinQueLaBodegaLoVea()
    {
        var (_, servicio, entregas) = Crear();

        await servicio.ObtenerAsync(Manana, "u1");
        var dia = await servicio.ObtenerAsync(Manana, "u1");

        Assert.Equal(2, dia.Sectores.Sum(s => s.Recetas.Count));
        Assert.Equal(6, Unica(dia, Carne).Porciones);
        Assert.Equal(EstadoImpresion.SinImprimir, dia.Estado);
        Assert.Empty((await entregas.ObtenerPendientesAsync()).Pendientes);
    }

    [Fact]
    public async Task UnDiaSinMenuQuedaVacio()
    {
        var (_, servicio, _) = Crear();

        var dia = await servicio.ObtenerAsync(Manana.AddDays(1), "u1");

        Assert.False(dia.TieneRecetas);
    }

    [Fact]
    public async Task CambiarLasPorcionesRecalculaLosIngredientesYAvisaLoQueNoAlcanza()
    {
        var (_, servicio, _) = Crear();
        var carne = Unica(await servicio.ObtenerAsync(Manana, "u1"), Carne);

        Assert.Null(await servicio.CambiarPorcionesAsync(carne.IdComanda, 12));
        var dia = await servicio.ObtenerAsync(Manana, "u1");

        var peceto = Unica(dia, Carne).Lineas.Single(l => l.IdIngrediente == Peceto);
        Assert.Equal(4m, peceto.Cantidad);
        Assert.NotNull(peceto.Hay);
        Assert.Equal(["Peceto"], dia.Faltantes);
    }

    [Fact]
    public async Task ModificarCambiaSoloEseDiaYAcompañaALasPorciones()
    {
        var (context, servicio, _) = Crear();
        var carne = Unica(await servicio.ObtenerAsync(Manana, "u1"), Carne);

        // El peceto pasa a nalga, la cebolla sube
        var error = await servicio.ModificarAsync(carne.IdComanda,
        [
            new LineaForm { IdOriginal = Peceto, IdIngrediente = Nalga, Cantidad = 2m },
            new LineaForm { IdOriginal = Cebolla, IdIngrediente = Cebolla, Cantidad = 1.5m }
        ]);
        Assert.Null(error);
        Assert.Null(await servicio.CambiarPorcionesAsync(carne.IdComanda, 12));

        var lineas = Unica(await servicio.ObtenerAsync(Manana, "u1"), Carne).Lineas;
        Assert.Equal(4m, lineas.Single(l => l.IdIngrediente == Nalga).Cantidad);
        Assert.Equal(Peceto, lineas.Single(l => l.IdIngrediente == Nalga).IdOriginal);
        Assert.Equal(3m, lineas.Single(l => l.IdIngrediente == Cebolla).Cantidad);
        Assert.Equal(2, context.Modificaciones.Count());
        Assert.Equal(2, context.IngredientesReceta.Count(i => i.IdReceta == Carne));
    }

    [Fact]
    public async Task LoQueSeQuitaNoVuelveYQuedaEnLosCambiosDelMenu()
    {
        var (context, servicio, _) = Crear();
        var dia = await servicio.ObtenerAsync(Manana, "u1");

        Assert.Null(await servicio.QuitarAsync(Unica(dia, Carne).IdComanda, "u1"));
        Assert.Null(await servicio.QuitarAsync(Unica(dia, Flan).IdComanda, "u1"));
        dia = await servicio.ObtenerAsync(Manana, "u1");

        Assert.False(dia.TieneRecetas);
        Assert.Empty(context.MenuItems);
        Assert.All(context.MenuCambios, c => Assert.Null(c.IdRecetaNueva));
        Assert.Equal(2, context.MenuCambios.Count());
    }

    [Fact]
    public async Task CambiarLaRecetaCambiaElMenuYConservaLasPorciones()
    {
        var (context, servicio, _) = Crear();
        var carne = Unica(await servicio.ObtenerAsync(Manana, "u1"), Carne);
        await servicio.CambiarPorcionesAsync(carne.IdComanda, 30);

        Assert.Null(await servicio.CambiarRecetaAsync(carne.IdComanda, Pollo, "No llegó el peceto", "u1"));
        var dia = await servicio.ObtenerAsync(Manana, "u1");

        Assert.Equal(30, Unica(dia, Pollo).Porciones);
        Assert.DoesNotContain(dia.Sectores.SelectMany(s => s.Recetas), r => r.IdReceta == Carne);
        Assert.Equal(Pollo, context.MenuItems.Single().IdReceta);
        Assert.Equal(Pollo, context.MenuCambios.Single().IdRecetaNueva);
    }

    [Fact]
    public async Task ImprimirSeLoMuestraALaBodegaYUnCambioPosteriorPideReimprimir()
    {
        var (_, servicio, entregas) = Crear();
        await servicio.ObtenerAsync(Manana, "u1");

        var impresion = await servicio.ImprimirAsync(Manana, false, "Cocina Test");
        Assert.NotNull(impresion.Pdf);
        Assert.Equal(2, (await entregas.ObtenerPendientesAsync()).Pendientes.Count);

        var dia = await servicio.ObtenerAsync(Manana, "u1");
        Assert.Equal(EstadoImpresion.Impresa, dia.Estado);

        await servicio.CambiarPorcionesAsync(Unica(dia, Carne).IdComanda, 12);
        dia = await servicio.ObtenerAsync(Manana, "u1");
        Assert.Equal(["Plato principal"], dia.SectoresCambiados);

        Assert.NotNull((await servicio.ImprimirAsync(Manana, true, "Cocina Test")).Pdf);
        dia = await servicio.ObtenerAsync(Manana, "u1");
        Assert.Equal(EstadoImpresion.Impresa, dia.Estado);
    }

    [Fact]
    public async Task LoEntregadoYLoDeAyerNoSeTocan()
    {
        var (context, servicio, _) = Crear();
        var dia = await servicio.ObtenerAsync(Manana, "u1");
        var flan = context.Comandas.Single(c => c.IdReceta == Flan);
        flan.Estado = EstadoComanda.Entregada;
        context.SaveChanges();

        Assert.NotNull(await servicio.CambiarPorcionesAsync(Unica(dia, Flan).IdComanda, 12));
        Assert.NotNull(await servicio.AgregarAsync(Ayer, Pollo, "u1"));
        Assert.NotNull((await servicio.ImprimirAsync(Ayer, false, "x")).Error);
    }

    [Fact]
    public async Task ElDiaArrancaConLasPorcionesDeLaUltimaVezYSinLasRecetasDadasDeBaja()
    {
        var (context, servicio, _) = Crear();
        context.Comandas.Add(new Comanda { IdReceta = Carne, Fecha = Manana.AddDays(-7), Porciones = 250, UsuarioId = "u1", IdPersona = 1 });
        context.Recetas.Find(Flan)!.Activo = false;
        context.SaveChanges();

        var dia = await servicio.ObtenerAsync(Manana, "u1");

        Assert.Equal(250, Unica(dia, Carne).Porciones);
        Assert.Single(dia.Sectores.SelectMany(s => s.Recetas));
    }

    [Fact]
    public async Task AgregarYCambiarElResponsable()
    {
        var (context, servicio, _) = Crear();
        context.Personas.Add(new Persona { IdPersona = 2, Nombre = "Marcos", Apellido = "Díaz" });
        context.SaveChanges();
        await servicio.ObtenerAsync(Manana, "u1");

        Assert.Null(await servicio.AgregarAsync(Manana, Pollo, "u1"));
        Assert.NotNull(await servicio.AgregarAsync(Manana, Pollo, "u1"));
        var pollo = Unica(await servicio.ObtenerAsync(Manana, "u1"), Pollo);
        Assert.Null(await servicio.CambiarResponsableAsync(pollo.IdComanda, 2));
        Assert.NotNull(await servicio.CambiarResponsableAsync(pollo.IdComanda, 99));

        Assert.Equal("Marcos Díaz", Unica(await servicio.ObtenerAsync(Manana, "u1"), Pollo).Responsable);
    }
}
