using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Tests;

public class MenuDelDiaServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 3, 10);   // el día que marca RelojDePrueba.Cualquiera()

    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.AddRange(
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" },
            new Persona { IdPersona = 1, Nombre = "Juan", Apellido = "Pérez" });
        context.SaveChanges();
        return context;
    }

    private static Receta Receta(ApplicationDbContext context, string nombre, string sector, bool fija = false)
    {
        var clasificacion = context.Clasificaciones.Local.FirstOrDefault(c => c.Nombre == sector)
            ?? context.Clasificaciones.Add(new Clasificacion { Nombre = sector }).Entity;
        var receta = new Receta { Codigo = nombre, Nombre = nombre, Clasificacion = clasificacion, PorcionesBase = 10, Fija = fija };
        context.Recetas.Add(receta);
        context.SaveChanges();
        return receta;
    }

    private static void Comanda(ApplicationDbContext context, Receta receta, int porciones,
        EstadoComanda estado = EstadoComanda.Pendiente, DateOnly? fecha = null)
    {
        context.Comandas.Add(new Comanda
        {
            IdReceta = receta.IdReceta, Porciones = porciones, Estado = estado,
            Fecha = fecha ?? Hoy, UsuarioId = "u1", IdPersona = 1
        });
        context.SaveChanges();
    }

    private static Task<ViewModels.MenuDelDiaViewModel> Obtener(ApplicationDbContext context) =>
        new MenuDelDiaService(context, RelojDePrueba.Cualquiera()).ObtenerHoyAsync();

    [Fact]
    public async Task SoloMuestraLasComandasDeHoy()
    {
        using var context = CrearContexto();
        Comanda(context, Receta(context, "Sopa", "Entrada"), 100);
        Comanda(context, Receta(context, "Guiso", "Entrada"), 50, fecha: Hoy.AddDays(1));

        var menu = await Obtener(context);

        Assert.Equal(1, menu.Recetas);
        Assert.Equal(100, menu.Porciones);
        Assert.Equal("Sopa", Assert.Single(Assert.Single(menu.Tarjetas).Platos).Nombre);
    }

    [Fact]
    public async Task DosComandasDeUnaReceta_SonUnPlatoQueFaltaEntregarHastaQueEstanLasDos()
    {
        using var context = CrearContexto();
        var sopa = Receta(context, "Sopa", "Entrada");
        Comanda(context, sopa, 100, EstadoComanda.Entregada);
        Comanda(context, sopa, 20);

        var plato = Assert.Single(Assert.Single((await Obtener(context)).Tarjetas).Platos);

        Assert.Equal(120, plato.Porciones);
        Assert.False(plato.Entregado);
    }

    [Fact]
    public async Task EnsaladasYPasteleria_SeparanLasFijasDeLasElaboradas()
    {
        using var context = CrearContexto();
        Comanda(context, Receta(context, "Lechuga", "Ensalada", fija: true), 150, EstadoComanda.Entregada);
        Comanda(context, Receta(context, "Waldorf", "Ensalada"), 60);
        Comanda(context, Receta(context, "Flan", "Postre", fija: true), 90);

        var menu = await Obtener(context);

        Assert.Empty(menu.Tarjetas);
        Assert.Equal(["Ensaladas", "Pastelería"], menu.Sectores.Select(s => s.Titulo));
        Assert.True(Assert.Single(menu.Sectores[0].Fijas).Entregado);
        Assert.Equal("Waldorf", Assert.Single(menu.Sectores[0].Elaboradas).Nombre);
        Assert.Equal("Flan", Assert.Single(menu.Sectores[1].Fijas).Nombre);
    }

    [Fact]
    public async Task LaTarjetaDelPrincipal_PoneLaGuarnicionDespuesYRotulaCadaUno()
    {
        using var context = CrearContexto();
        Comanda(context, Receta(context, "Arroz", "Guarnición"), 100);
        Comanda(context, Receta(context, "Pollo", "Plato Principal"), 100);

        var platos = Assert.Single((await Obtener(context)).Tarjetas).Platos;

        Assert.Equal(["Pollo", "Arroz"], platos.Select(p => p.Nombre));
        Assert.Equal(["Principal", "Guarnición"], platos.Select(p => p.Rotulo!));
    }

    [Fact]
    public async Task MarcaElVegetarianoYElPlatoQueSeCambio()
    {
        using var context = CrearContexto();
        var anterior = Receta(context, "Ñoquis", "Opcional");
        var tarta = Receta(context, "Tarta", "Opcional");
        Comanda(context, tarta, 40);
        context.MenuItems.Add(new MenuItem { Fecha = Hoy, Fila = FilaMenu.Vegetariano, IdReceta = tarta.IdReceta });
        context.MenuCambios.Add(new MenuCambio
        {
            Fecha = Hoy, Fila = FilaMenu.Vegetariano, UsuarioId = "u1",
            IdRecetaAnterior = anterior.IdReceta, IdRecetaNueva = tarta.IdReceta
        });
        context.SaveChanges();

        var plato = Assert.Single(Assert.Single((await Obtener(context)).Tarjetas).Platos);

        Assert.True(plato.Vegetariano);
        Assert.Equal("Vegetariano", plato.Rotulo);
        Assert.Equal("Ñoquis", plato.Reemplaza);
    }

    [Fact]
    public async Task UnSectorSinTarjetaPropia_NoDesaparece()
    {
        using var context = CrearContexto();
        Comanda(context, Receta(context, "Pan", "Panadería"), 30);

        var tarjeta = Assert.Single((await Obtener(context)).Tarjetas);

        Assert.Equal("Otros", tarjeta.Titulo);
    }
}
