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

        var armado = await servicio.ArmarComandaAsync(dia);

        Assert.Null(armado.Error);
        var carrito = armado.Carrito!;
        Assert.Equal(dia, carrito.Fecha);
        Assert.Equal(["Ensalada César", "Ñoquis"], carrito.Items.Select(i => i.Nombre));
    }

    [Fact]
    public async Task ArmarComanda_TraeLasPorcionesDeLaUltimaVezEnUnDiaParecido()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        var dia = Hoy.ProximoDiaHabil();   // miércoles 11/3
        await servicio.AgregarAsync(dia, FilaMenu.Entrada, Ensalada);
        await servicio.AgregarAsync(dia, FilaMenu.PlatoPrincipal, Noquis);
        context.Comandas.Add(new Comanda { IdReceta = Ensalada, Fecha = dia.AddDays(-7), Porciones = 250, PorcionesSobrantes = 12, UsuarioId = "u1", IdPersona = 1 });
        context.SaveChanges();

        var items = (await servicio.ArmarComandaAsync(dia)).Carrito!.Items;

        Assert.Equal((250, 12), (items[0].PorcionesDe, items[0].UltimaVez!.Sobraron));
        Assert.Null(items[1].PorcionesDe);   // los ñoquis nunca se hicieron
    }

    [Fact]
    public async Task ArmarComanda_DeUnDiaSinMenuODeUnDiaQueYaPaso_Falla()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.AgregarAsync(Hoy.AddDays(-7).Lunes(), FilaMenu.Entrada, Ensalada);

        Assert.NotNull((await servicio.ArmarComandaAsync(Hoy.ProximoDiaHabil())).Error);   // sin menú
        Assert.NotNull((await servicio.ArmarComandaAsync(Hoy.AddDays(-7).Lunes())).Error);   // ya pasó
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

        var armado = await servicio.ArmarComandaAsync(dia);

        Assert.Equal("Ensalada César", Assert.Single(armado.Carrito!.Items).Nombre);
    }

    // ---------- Reemplazar un plato ----------

    private static async Task<(ApplicationDbContext, int)> ConPlatoAsync(DateOnly fecha, int receta = Ensalada)
    {
        var context = CrearContexto();
        context.Users.Add(new ApplicationUser { Id = "u1", UserName = "cocina@recetario.local" });
        context.SaveChanges();
        await Servicio(context).AgregarAsync(fecha, FilaMenu.Entrada, receta);
        return (context, context.MenuItems.Single().IdMenuItem);
    }

    [Fact]
    public async Task Reemplazar_CambiaElPlatoEnLaMismaFila_YDejaElCambioAsentado()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;

        var error = await Servicio(context).ReemplazarAsync(id, Noquis, "  no llegó la lechuga ", "u1");

        Assert.Null(error);
        var plato = context.MenuItems.Single();
        Assert.Equal((Noquis, FilaMenu.Entrada), (plato.IdReceta, plato.Fila));
        var cambio = Assert.Single(context.MenuCambios);
        Assert.Equal((Hoy.AddDays(1), FilaMenu.Entrada, Ensalada, Noquis, "no llegó la lechuga", "u1"),
            (cambio.Fecha, cambio.Fila, cambio.IdRecetaAnterior, cambio.IdRecetaNueva, cambio.Motivo, cambio.UsuarioId));
        Assert.Equal(RelojDePrueba.Cualquiera().Ahora(), cambio.Registrado);
    }

    [Fact]
    public async Task Reemplazar_SinMotivo_LoGuardaVacio()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;

        await Servicio(context).ReemplazarAsync(id, Noquis, "   ", "u1");

        Assert.Null(context.MenuCambios.Single().Motivo);
    }

    [Fact]
    public async Task Reemplazar_UnDiaQueYaPaso_NoSePermite()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(-1));
        using var _ = context;

        var error = await Servicio(context).ReemplazarAsync(id, Noquis, null, "u1");

        Assert.Contains("ya pasó", error);
        Assert.Empty(context.MenuCambios);
        Assert.Equal(Ensalada, context.MenuItems.Single().IdReceta);
    }

    [Fact]
    public async Task Reemplazar_HoyTodavíaSePuede()
    {
        var (context, id) = await ConPlatoAsync(Hoy);
        using var _ = context;

        Assert.Null(await Servicio(context).ReemplazarAsync(id, Noquis, null, "u1"));
    }

    [Theory]
    [InlineData(Ensalada, "distinta")]          // la misma que ya está
    [InlineData(Antigua, "dada de baja")]
    [InlineData(99, "no existe")]
    public async Task Reemplazar_ConUnaRecetaQueNoCorresponde_NoCambiaNada(int receta, string parteDelError)
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;

        var error = await Servicio(context).ReemplazarAsync(id, receta, null, "u1");

        Assert.Contains(parteDelError, error);
        Assert.Empty(context.MenuCambios);
        Assert.Equal(Ensalada, context.MenuItems.Single().IdReceta);
    }

    [Fact]
    public async Task Reemplazar_PorUnaQueYaEstaEseDia_NoSePermite()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;
        await Servicio(context).AgregarAsync(Hoy.AddDays(1), FilaMenu.PlatoPrincipal, Noquis);

        var error = await Servicio(context).ReemplazarAsync(id, Noquis, null, "u1");

        Assert.Contains("ya está en el menú", error);
        Assert.Empty(context.MenuCambios);
    }

    [Fact]
    public async Task Reemplazar_ConUnMotivoDemasiadoLargo_NoSePermite()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;

        var error = await Servicio(context).ReemplazarAsync(id, Noquis, new string('x', 201), "u1");

        Assert.Contains("200", error);
        Assert.Empty(context.MenuCambios);
    }

    [Fact]
    public async Task Reemplazar_UnPlatoQueYaNoEsta_AvisaSinRomper()
    {
        var (context, _) = await ConPlatoAsync(Hoy.AddDays(1));
        using var __ = context;

        Assert.Contains("ya no está", await Servicio(context).ReemplazarAsync(999, Noquis, null, "u1"));
    }

    [Fact]
    public async Task ParaReemplazar_OfreceSoloLasRecetasQueTodavíaNoEstanEseDia()
    {
        var (context, id) = await ConPlatoAsync(Hoy.AddDays(1));
        using var _ = context;

        var formulario = (await Servicio(context).ObtenerParaReemplazarAsync(id))!;

        Assert.Equal("Ensalada César", formulario.Actual);
        // Ñoquis sí; la propia ensalada ya está en el día y "Plato viejo" está de baja
        Assert.Equal(new[] { "Ñoquis" }, formulario.Recetas.Select(r => r.Nombre));
        Assert.Null(await Servicio(context).ObtenerParaReemplazarAsync(999));
    }

    [Fact]
    public async Task Cambios_SonLosDeLaSemana_PorDia_YConElTextoParaEnviar()
    {
        var (context, id) = await ConPlatoAsync(new DateOnly(2026, 3, 11));   // miércoles
        using var _ = context;
        var servicio = Servicio(context);
        await servicio.ReemplazarAsync(id, Noquis, "no llegó la lechuga", "u1");
        // Otra semana: no entra
        await servicio.AgregarAsync(new DateOnly(2026, 3, 18), FilaMenu.Entrada, Ensalada);
        await servicio.ReemplazarAsync(context.MenuItems.Single(m => m.Fecha == new DateOnly(2026, 3, 18)).IdMenuItem, Noquis, null, "u1");

        var semana = await servicio.ObtenerCambiosAsync(new DateOnly(2026, 3, 13));   // el viernes

        var cambio = Assert.Single(semana.Cambios);
        Assert.Equal(("Ensalada César", "Ñoquis", "cocina@recetario.local"), (cambio.Anterior, cambio.Nueva, cambio.Usuario));
        Assert.Equal(new DateOnly(2026, 3, 9), semana.Lunes);
        // Con la máquina en inglés, como la del CI, el texto tiene que salir igual en castellano
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
        var lineas = semana.Texto().Split('\n');
        Assert.Equal("Cambios de menú · semana del 9 de marzo", lineas[0]);
        Assert.Contains("Miércoles 11/3", lineas);
        Assert.Contains("- Entrada: Ensalada César → Ñoquis (no llegó la lechuga)", lineas);
    }

    [Fact]
    public async Task Cambios_SinNingunoEnLaSemana_NoHayTexto()
    {
        using var context = CrearContexto();

        var semana = await Servicio(context).ObtenerCambiosAsync(Hoy);

        Assert.Empty(semana.Cambios);
        Assert.Equal(string.Empty, semana.Texto());
    }

    private const int Lechuga = 4;   // ensalada fija
    private const int Waldorf = 5;   // ensalada del día

    private static void ConEnsaladas(ApplicationDbContext context)
    {
        var sector = new Clasificacion { IdClasificacion = 3, Nombre = "Ensalada" };
        var fija = Receta(Lechuga, "Lechuga", sector);
        fija.Fija = true;
        context.AddRange(sector, fija, Receta(Waldorf, "Waldorf", sector));
        context.SaveChanges();
    }

    [Fact]
    public async Task Semana_SeparaLasEnsaladasFijas_QueNoSeCarganEnElMenu()
    {
        using var context = CrearContexto();
        ConEnsaladas(context);

        var semana = await Servicio(context).ObtenerSemanaAsync(Lunes);

        Assert.Equal("Lechuga", Assert.Single(semana.EnsaladasFijas).Nombre);
        Assert.Empty(semana.PostresFijos);
    }

    [Fact]
    public async Task Semana_UnPlatoCambiado_DiceCualEstabaAntes()
    {
        using var context = CrearContexto();
        context.Users.Add(new ApplicationUser { Id = "u1", Nombre = "Cocina", Apellido = "Test", UserName = "cocina" });
        context.SaveChanges();
        var servicio = Servicio(context);
        var fecha = RelojDePrueba.Cualquiera().Hoy().AddDays(7).Lunes();
        await servicio.AgregarAsync(fecha, FilaMenu.Entrada, Ensalada);
        await servicio.ReemplazarAsync(context.MenuItems.Single().IdMenuItem, Noquis, null, "u1");

        var semana = await servicio.ObtenerSemanaAsync(fecha);

        Assert.Equal("Ensalada César", Assert.Single(semana.Dias[0].Platos).Anterior);
    }

    [Fact]
    public async Task ArmarComanda_SumaLasEnsaladasFijasAlMenuDelDia()
    {
        using var context = CrearContexto();
        ConEnsaladas(context);
        var servicio = Servicio(context);
        var fecha = RelojDePrueba.Cualquiera().Hoy().AddDays(7).Lunes();
        await servicio.AgregarAsync(fecha, FilaMenu.Ensalada, Waldorf);

        var armado = await servicio.ArmarComandaAsync(fecha);

        Assert.Equal([Waldorf, Lechuga], armado.Carrito!.Items.Select(i => i.IdReceta));
    }
}
