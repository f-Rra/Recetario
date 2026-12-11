using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Tests;

// El menú de la semana: qué recetas van cada día, en las filas de la planilla
public class MenuServiceTests
{
    private static readonly DateOnly Lunes = new(2026, 12, 7);

    private const int Ensalada = 1;
    private const int Noquis = 2;
    private const int Antigua = 3;   // dada de baja

    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var entrada = new Clasificacion { IdClasificacion = 1, Nombre = "Entrada" };
        var principal = new Clasificacion { IdClasificacion = 2, Nombre = "Plato Principal" };
        context.AddRange(
            entrada, principal,
            Receta(Ensalada, "Ensalada César", entrada),
            Receta(Noquis, "Ñoquis", principal),
            Receta(Antigua, "Plato viejo", principal, activo: false));
        context.SaveChanges();
        return context;
    }

    private static Receta Receta(int id, string nombre, Clasificacion sector, bool activo = true) => new()
    {
        IdReceta = id, Codigo = $"REC{id:000}", Nombre = nombre, IdClasificacion = sector.IdClasificacion,
        Clasificacion = sector, PorcionesBase = 6, Activo = activo
    };

    private static MenuService Servicio(ApplicationDbContext context) =>
        new(context, new ComandaService(context, RelojDePrueba.Cualquiera()), RelojDePrueba.Cualquiera());

    [Theory]
    [InlineData("2026-12-07", "2026-12-07")]   // lunes
    [InlineData("2026-12-09", "2026-12-07")]   // miércoles
    [InlineData("2026-12-11", "2026-12-07")]   // viernes
    [InlineData("2026-12-12", "2026-12-07")]   // sábado: es de la semana que termina
    [InlineData("2026-12-13", "2026-12-07")]   // domingo
    [InlineData("2026-12-14", "2026-12-14")]
    public void ElLunes_DeCualquierDiaDeLaSemana(string dia, string esperado)
    {
        Assert.Equal(DateOnly.Parse(esperado), DateOnly.Parse(dia).Lunes());
    }

    [Fact]
    public async Task Agregar_PoneLaRecetaEnSuFilaYDia()
    {
        using var context = CrearContexto();

        Assert.Null(await Servicio(context).AgregarAsync(Lunes.AddDays(2), FilaMenu.Entrada, Ensalada));

        var semana = await Servicio(context).ObtenerSemanaAsync(Lunes.AddDays(4));   // el viernes
        Assert.Equal(Lunes, semana.Lunes);
        Assert.Equal(5, semana.Dias.Count);
        var plato = Assert.Single(semana.Dias[2].Platos);
        Assert.Equal((FilaMenu.Entrada, "Ensalada César"), (plato.Fila, plato.Receta));
        Assert.All(semana.Dias.Where(d => d.Fecha != Lunes.AddDays(2)), d => Assert.Empty(d.Platos));
        // Solo se ofrecen las activas
        Assert.Equal(2, semana.Recetas.Count);
    }

    [Fact]
    public async Task Agregar_UnaFilaAdmiteVariosPlatos_PeroNoLaMismaRecetaDosVeces()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);

        Assert.Null(await servicio.AgregarAsync(Lunes, FilaMenu.Opcion, Ensalada));
        Assert.Null(await servicio.AgregarAsync(Lunes, FilaMenu.Opcion, Noquis));
        Assert.NotNull(await servicio.AgregarAsync(Lunes, FilaMenu.Entrada, Ensalada));

        Assert.Equal(2, await context.MenuItems.CountAsync());
    }

    [Theory]
    [InlineData("2026-12-12", Ensalada)]   // sábado
    [InlineData("2026-12-13", Ensalada)]   // domingo
    [InlineData("2026-12-07", 99)]         // no existe
    [InlineData("2026-12-07", Antigua)]    // dada de baja
    public async Task Agregar_ConDatosInvalidos_Falla(string fecha, int receta)
    {
        using var context = CrearContexto();

        Assert.NotNull(await Servicio(context).AgregarAsync(DateOnly.Parse(fecha), FilaMenu.Entrada, receta));
        Assert.Empty(context.MenuItems);
    }

    [Fact]
    public async Task Agregar_SinFila_Falla()
    {
        using var context = CrearContexto();

        Assert.NotNull(await Servicio(context).AgregarAsync(Lunes, (FilaMenu)0, Ensalada));
    }

    [Fact]
    public async Task Quitar_SacaElPlato_YUnoInexistenteNoFalla()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Lunes, FilaMenu.Entrada, Ensalada);

        await servicio.QuitarAsync((await context.MenuItems.SingleAsync()).IdMenuItem);
        await servicio.QuitarAsync(99);

        Assert.Empty(context.MenuItems);
    }

    [Fact]
    public async Task Copiar_RepiteLaSemanaEnOtra_ConLosMismosDiasYFilas()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Lunes, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(Lunes.AddDays(3), FilaMenu.PlatoPrincipal, Noquis);

        Assert.Null(await servicio.CopiarSemanaAsync(Lunes, Lunes.AddDays(14).AddDays(2)));   // cualquier día de la destino

        var copia = await servicio.ObtenerSemanaAsync(Lunes.AddDays(14));
        Assert.Equal("Ensalada César", Assert.Single(copia.Dias[0].Platos).Receta);
        var jueves = Assert.Single(copia.Dias[3].Platos);
        Assert.Equal((FilaMenu.PlatoPrincipal, "Ñoquis"), (jueves.Fila, jueves.Receta));
        // La original no se toca
        Assert.Equal(2, (await servicio.ObtenerSemanaAsync(Lunes)).Dias.Sum(d => d.Platos.Count));
    }

    [Fact]
    public async Task Copiar_NoPisaUnaSemanaConPlatos_NiCopiaUnaVacia_NiUnaConsigoMisma()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Lunes, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(Lunes.AddDays(7), FilaMenu.Entrada, Noquis);

        Assert.NotNull(await servicio.CopiarSemanaAsync(Lunes, Lunes.AddDays(7)));   // destino con platos
        Assert.NotNull(await servicio.CopiarSemanaAsync(Lunes.AddDays(21), Lunes.AddDays(28)));   // origen vacío
        Assert.NotNull(await servicio.CopiarSemanaAsync(Lunes, Lunes.AddDays(2)));   // la misma semana
        Assert.Equal(2, await context.MenuItems.CountAsync());
    }

    [Fact]
    public async Task Copiar_DejaAfueraLasRecetasQueSeDieronDeBaja()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Lunes, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(Lunes, FilaMenu.PlatoPrincipal, Noquis);
        (await context.Recetas.FindAsync(Noquis))!.Activo = false;
        await context.SaveChangesAsync();

        await servicio.CopiarSemanaAsync(Lunes, Lunes.AddDays(7));

        var copia = await servicio.ObtenerSemanaAsync(Lunes.AddDays(7));
        Assert.Equal("Ensalada César", Assert.Single(copia.Dias[0].Platos).Receta);
    }

    // ---------- Armar la comanda desde el menú ----------

    private static DateOnly Hoy => RelojDePrueba.Cualquiera().Hoy();

    [Fact]
    public async Task ArmarComanda_LlevaLasRecetasDelDiaALaComandera_EnElOrdenDeLaPlanilla()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        var dia = Hoy.ProximoDiaHabil();
        await servicio.AgregarAsync(dia, FilaMenu.PlatoPrincipal, Noquis);
        await servicio.AgregarAsync(dia, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(dia.ProximoDiaHabil(), FilaMenu.Entrada, Ensalada);   // otro día: no va

        var armado = await servicio.ArmarComandaAsync(dia, 120);

        Assert.Null(armado.Error);
        var carrito = armado.Carrito!;
        Assert.Equal((120, dia), (carrito.Comensales, carrito.Fecha));
        Assert.Equal(["Ensalada César", "Ñoquis"], carrito.Items.Select(i => i.Nombre));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ArmarComanda_SinProyeccion_Falla(int comensales)
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Hoy.ProximoDiaHabil(), FilaMenu.Entrada, Ensalada);

        Assert.NotNull((await servicio.ArmarComandaAsync(Hoy.ProximoDiaHabil(), comensales)).Error);
    }

    [Fact]
    public async Task ArmarComanda_DeUnDiaSinMenuODeUnDiaQueYaPaso_Falla()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Hoy.AddDays(-7).Lunes(), FilaMenu.Entrada, Ensalada);

        Assert.NotNull((await servicio.ArmarComandaAsync(Hoy.ProximoDiaHabil(), 50)).Error);   // sin menú
        Assert.NotNull((await servicio.ArmarComandaAsync(Hoy.AddDays(-7).Lunes(), 50)).Error);   // ya pasó
    }

    [Fact]
    public async Task ArmarComanda_DejaAfueraLasRecetasDadasDeBaja()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        var dia = Hoy.ProximoDiaHabil();
        await servicio.AgregarAsync(dia, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(dia, FilaMenu.PlatoPrincipal, Noquis);
        (await context.Recetas.FindAsync(Noquis))!.Activo = false;
        await context.SaveChangesAsync();

        var armado = await servicio.ArmarComandaAsync(dia, 50);

        Assert.Equal("Ensalada César", Assert.Single(armado.Carrito!.Items).Nombre);
    }
}
