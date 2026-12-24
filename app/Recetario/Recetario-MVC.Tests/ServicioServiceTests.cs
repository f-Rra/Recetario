using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Tests;

// Lo que sobró de cada plato al terminar el servicio
public class ServicioServiceTests
{
    private static DateOnly Hoy => RelojDePrueba.Cualquiera().Hoy();   // 2026-03-10

    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var entrada = new Clasificacion { IdClasificacion = 1, Nombre = "Entrada" };
        var principal = new Clasificacion { IdClasificacion = 2, Nombre = "Plato Principal" };
        context.AddRange(
            entrada, principal,
            new Receta { IdReceta = 1, Codigo = "REC001", Nombre = "Sopa", IdClasificacion = 1, Clasificacion = entrada, PorcionesBase = 6 },
            new Receta { IdReceta = 2, Codigo = "REC002", Nombre = "Ñoquis", IdClasificacion = 2, Clasificacion = principal, PorcionesBase = 6 },
            Comanda(1, 1, Hoy, 100),
            Comanda(2, 2, Hoy, 200),
            Comanda(3, 2, Hoy.AddDays(-1), 150));
        context.SaveChanges();
        return context;
    }

    private static Comanda Comanda(int id, int receta, DateOnly fecha, int porciones) => new()
    {
        IdComanda = id, IdReceta = receta, Fecha = fecha, Porciones = porciones, UsuarioId = "u1", IdPersona = 1
    };

    private static ServicioService Servicio(ApplicationDbContext context) =>
        new(context, RelojDePrueba.Cualquiera());

    [Fact]
    public async Task ElDia_ListaLasComandasPorSector_ConLoCocinado()
    {
        using var context = CrearContexto();

        var dia = await Servicio(context).ObtenerDiaAsync(Hoy);

        Assert.Equal(new[] { "Sopa", "Ñoquis" }, dia.Comandas.Select(c => c.Receta));
        Assert.Equal(new[] { 100, 200 }, dia.Comandas.Select(c => c.Porciones));
        Assert.All(dia.Comandas, c => Assert.Null(c.Sobrantes));
        Assert.All(dia.Comandas, c => Assert.Null(c.Servidas));
    }

    [Fact]
    public async Task Anotar_GuardaLoQueSobro_YCalculaLoServido()
    {
        using var context = CrearContexto();

        var error = await Servicio(context).AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = 12, [2] = 0 });

        Assert.Null(error);
        var dia = await Servicio(context).ObtenerDiaAsync(Hoy);
        Assert.Equal(new int?[] { 12, 0 }, dia.Comandas.Select(c => c.Sobrantes));
        Assert.Equal(new int?[] { 88, 200 }, dia.Comandas.Select(c => c.Servidas));
    }

    [Fact]
    public async Task Anotar_VacioDejaLaComandaSinAnotar_YSePuedeCorregir()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = 12 });

        await servicio.AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = 20 });
        Assert.Equal(20, context.Comandas.Find(1)!.PorcionesSobrantes);

        await servicio.AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = null });
        Assert.Null(context.Comandas.Find(1)!.PorcionesSobrantes);
    }

    [Theory]
    [InlineData(-1, "negativo")]
    [InlineData(101, "más de las 100")]
    public async Task Anotar_UnaCantidadQueNoVale_NoGuardaNinguna(int cantidad, string parteDelError)
    {
        using var context = CrearContexto();

        var error = await Servicio(context).AnotarAsync(Hoy, new Dictionary<int, int?> { [2] = 5, [1] = cantidad });

        Assert.Contains(parteDelError, error);
        Assert.All(context.Comandas, c => Assert.Null(c.PorcionesSobrantes));   // todo o nada
    }

    [Fact]
    public async Task Anotar_PuedenSobrarTodasLasPorciones()
    {
        using var context = CrearContexto();

        Assert.Null(await Servicio(context).AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = 100 }));
        Assert.Equal(0, (await Servicio(context).ObtenerDiaAsync(Hoy)).Comandas[0].Servidas);
    }

    [Fact]
    public async Task Anotar_UnServicioQueTodaviaNoPaso_NoSePermite()
    {
        using var context = CrearContexto();
        context.Comandas.Add(Comanda(4, 1, Hoy.AddDays(1), 50));
        context.SaveChanges();

        var error = await Servicio(context).AnotarAsync(Hoy.AddDays(1), new Dictionary<int, int?> { [4] = 1 });

        Assert.Contains("todavía no pasó", error);
        Assert.Null(context.Comandas.Find(4)!.PorcionesSobrantes);
    }

    [Fact]
    public async Task Anotar_SoloTocaLasComandasDeEseDia()
    {
        using var context = CrearContexto();

        // La 3 es de ayer: con la fecha de hoy no se encuentra y se ignora
        await Servicio(context).AnotarAsync(Hoy, new Dictionary<int, int?> { [3] = 10, [1] = 5 });

        Assert.Null(context.Comandas.Find(3)!.PorcionesSobrantes);
        Assert.Equal(5, context.Comandas.Find(1)!.PorcionesSobrantes);
    }

    [Fact]
    public async Task ElDia_TraeLasUltimasTresVecesAnotadasDeCadaPlato()
    {
        using var context = CrearContexto();
        for (var i = 1; i <= 4; i++)
        {
            var anterior = Comanda(10 + i, 1, Hoy.AddDays(-7 * i), 100);
            anterior.PorcionesSobrantes = i;
            context.Comandas.Add(anterior);
        }
        context.SaveChanges();

        var dia = await Servicio(context).ObtenerDiaAsync(Hoy);

        Assert.Equal(new[] { 1, 2, 3 }, dia.Comandas[0].Historial.Select(h => h.Sobrantes));
        Assert.Equal(Hoy.AddDays(-7), dia.Comandas[0].Historial[0].Fecha);
        Assert.Empty(dia.Comandas[1].Historial);   // la de ayer quedó sin anotar
    }

    [Fact]
    public async Task ElDia_CuentaLoAnotadoDeCadaDiaDeLaSemana()
    {
        using var context = CrearContexto();
        await Servicio(context).AnotarAsync(Hoy, new Dictionary<int, int?> { [1] = 12 });

        var semana = (await Servicio(context).ObtenerDiaAsync(Hoy)).Semana;

        Assert.Equal(5, semana.Count);
        Assert.Equal((1, 2), (semana[1].Anotados, semana[1].Total));   // martes: hoy
        Assert.Equal((0, 1), (semana[0].Anotados, semana[0].Total));   // lunes: ayer
    }
}
