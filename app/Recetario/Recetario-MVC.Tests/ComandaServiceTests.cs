using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

public class ComandaServiceTests
{
    // Ids del escenario base
    private const int Noquis = 1;      // Plato Principal, base 6, lleva 0,625 kg de Harina
    private const int Decoracion = 2;  // sector sin responsable propio
    private const int Harina = 1;      // stock 10
    private const int Integral = 2;    // stock 5
    private const int Perejil = 3;     // stock 4, ingrediente de la decoración

    /// <summary>
    /// Receta "Ñoquis" (6 porciones, 0,625 kg brutos de Harina) con responsable
    /// de sector, más una decoración cuyo sector no tiene responsable propio.
    /// </summary>
    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            // InMemory no soporta transacciones: la atomicidad real la cubre SQL Server
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new ApplicationDbContext(opciones);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var principal = new Clasificacion { IdClasificacion = 1, Nombre = "Plato Principal" };
        var deco = new Clasificacion { IdClasificacion = 2, Nombre = "Decoración" };

        context.AddRange(
            kg, principal, deco,
            new Ingrediente { IdIngrediente = Harina, Codigo = "ING001", Descripcion = "Harina 000", IdUnidad = 1, Unidad = kg, StockActual = 10m },
            new Ingrediente { IdIngrediente = Integral, Codigo = "ING002", Descripcion = "Harina integral", IdUnidad = 1, Unidad = kg, StockActual = 5m },
            new Ingrediente { IdIngrediente = Perejil, Codigo = "ING003", Descripcion = "Perejil", IdUnidad = 1, Unidad = kg, StockActual = 4m },
            new Receta { IdReceta = Noquis, Codigo = "REC001", Nombre = "Ñoquis", IdClasificacion = 1, Clasificacion = principal, PorcionesBase = 6, Activo = true },
            new Receta { IdReceta = Decoracion, Codigo = "REC002", Nombre = "Guarnición", IdClasificacion = 2, Clasificacion = deco, PorcionesBase = 6, Activo = true },
            new Persona { IdPersona = 1, Nombre = "María", Apellido = "López", Sectores = [principal] },
            new ApplicationUser { Id = "u1", Nombre = "Cocina", Apellido = "Test" });

        context.IngredientesReceta.AddRange(
            new IngredienteReceta { IdReceta = Noquis, IdIngrediente = Harina, CantNeta = 0.5m, Rendimiento = 80m, CantBruta = 0.625m, IdUnidad = 1 },
            new IngredienteReceta { IdReceta = Decoracion, IdIngrediente = Perejil, CantNeta = 0.1m, Rendimiento = 100m, CantBruta = 0.1m, IdUnidad = 1 });

        context.SaveChanges();
        return context;
    }

    private static CarritoComanda Carrito(int comensales, params CarritoItem[] items) =>
        new() { Comensales = comensales, Items = items.ToList() };

    private static CarritoItem ItemNoquis(params ModificacionCarrito[] modificaciones) => new()
    {
        IdReceta = Noquis,
        Nombre = "Ñoquis",
        Clasificacion = "Plato Principal",
        IdClasificacion = 1,
        PorcionesBase = 6,
        Modificaciones = modificaciones.ToList()
    };

    private static CarritoItem ItemDecoracion() => new()
    {
        IdReceta = Decoracion,
        Nombre = "Guarnición",
        Clasificacion = "Decoración",
        IdClasificacion = 2,
        PorcionesBase = 6
    };

    // El stock ya no baja al generar sino al entregar: para probar cuánto baja se recorre el camino
    // entero (generar y entregar)
    private static async Task<ResultadoGeneracion> GenerarYEntregarAsync(
        ApplicationDbContext context, ComandaService servicio, CarritoComanda carrito)
    {
        var resultado = await servicio.GenerarAsync(carrito, "u1");
        var entregas = new EntregaService(context, RelojDePrueba.Cualquiera());
        foreach (var id in resultado.IdsComandas)
        {
            var entrega = await entregas.EntregarAsync(id, "u1");
            Assert.True(entrega.Ok, entrega.Error);
        }

        return resultado;
    }

    [Fact]
    public async Task Generar_DejaLaComandaPendiente_SinTocarElStock()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(Carrito(12, ItemNoquis()), "u1");

        Assert.True(resultado.Ok);
        Assert.Equal(EstadoComanda.Pendiente, (await context.Comandas.SingleAsync()).Estado);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Empty(context.MovimientosStock);
        // Lo que se va a necesitar queda guardado para la entrega
        Assert.Equal(1.5m, (await context.IngredientesComanda.SingleAsync()).Cantidad);
    }

    [Theory]
    [InlineData("2026-12-09", "2026-12-10")]   // miércoles: el jueves
    [InlineData("2026-12-11", "2026-12-14")]   // viernes: el lunes
    [InlineData("2026-12-12", "2026-12-14")]   // sábado: el lunes
    public void ProximoDiaHabil_SalteaElFinDeSemana(string hoy, string esperado)
    {
        Assert.Equal(DateOnly.Parse(esperado), DateOnly.Parse(hoy).ProximoDiaHabil());
    }

    [Fact]
    public async Task Generar_GuardaLaFechaElegida()
    {
        using var context = CrearContexto();
        var carrito = Carrito(12, ItemNoquis());
        carrito.Fecha = RelojDePrueba.Cualquiera().Hoy().AddDays(5);

        await new ComandaService(context, RelojDePrueba.Cualquiera()).GenerarAsync(carrito, "u1");

        Assert.Equal(carrito.Fecha, (await context.Comandas.SingleAsync()).Fecha);
    }

    [Fact]
    public async Task Generar_ParaUnDiaQueYaPaso_Falla()
    {
        using var context = CrearContexto();
        var carrito = Carrito(12, ItemNoquis());
        carrito.Fecha = RelojDePrueba.Cualquiera().Hoy().AddDays(-1);

        var resultado = await new ComandaService(context, RelojDePrueba.Cualquiera()).GenerarAsync(carrito, "u1");

        Assert.False(resultado.Ok);
        Assert.Empty(context.Comandas);
    }

    [Fact]
    public async Task Entregar_DescuentaElStockEscaladoALosComensales()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        // 12 comensales sobre base 6 → factor 2 → 1,25 kg, que redondea a 1,5
        var resultado = await GenerarYEntregarAsync(context, servicio, Carrito(12, ItemNoquis()));

        Assert.True(resultado.Ok);
        Assert.Single(resultado.IdsComandas);
        Assert.Equal(8.5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Generar_VariasRecetas_RegistraUnaComandaPorReceta()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(
            Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        Assert.True(resultado.Ok);
        Assert.Equal(2, resultado.IdsComandas.Count);
        Assert.Equal(2, await context.Comandas.CountAsync());
        Assert.All(await context.Comandas.ToListAsync(), c => Assert.Equal(6, c.Porciones));
    }

    [Fact]
    public async Task Generar_CadaRecetaUsaSuEstimado_YLaQueNoTieneUsaLaProyeccion()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var noquis = ItemNoquis();
        noquis.Comensales = 12; // estimado propio
        var deco = ItemDecoracion(); // sin estimado: los 6 proyectados

        var resultado = await GenerarYEntregarAsync(context, servicio, Carrito(6, noquis, deco));

        Assert.True(resultado.Ok);
        var comandas = await context.Comandas.Include(c => c.Receta).ToListAsync();
        Assert.Equal(12, comandas.Single(c => c.Receta.Codigo == "REC001").Porciones);
        Assert.Equal(6, comandas.Single(c => c.Receta.Codigo == "REC002").Porciones);
        // Ñoquis para 12 (factor 2 → 1,25 kg, redondea a 1,5), no para los 6 proyectados
        Assert.Equal(8.5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Equal(12, resultado.Secciones.Single(s => s.Receta == "Ñoquis").Comensales);
        Assert.Equal(6, resultado.Secciones.Single(s => s.Receta == "Guarnición").Comensales);
    }

    [Theory]
    [InlineData(100, 40, 40)]
    [InlineData(25, 40, 10)]
    [InlineData(10, 25, 3)]   // 2,5 redondea para arriba: mejor que sobre a que falte
    [InlineData(1, 10, 1)]    // nunca baja de uno
    [InlineData(80, 100, 80)]
    public void ElSugerido_EsLaParteQueLaEligeDeLosQueIngresaron(int ingresaron, int porcentaje, int esperado)
    {
        var item = ItemNoquis();
        item.PorcentajeEleccion = porcentaje;

        Assert.Equal(esperado, Carrito(ingresaron, item).ComensalesSugeridos(item));
    }

    [Fact]
    public void SinPorcentaje_ElSugeridoSonTodosLosQueIngresaron()
    {
        var item = ItemNoquis();

        Assert.Equal(80, Carrito(80, item).ComensalesSugeridos(item));
    }

    [Fact]
    public void ElEstimadoCargadoGanaSobreElSugerido()
    {
        var item = ItemNoquis();
        item.PorcentajeEleccion = 40;
        item.Comensales = 55;

        Assert.Equal(55, Carrito(100, item).ComensalesDe(item));
    }

    [Fact]
    public async Task ObtenerParaCarrito_TraeElPorcentajeDeLaReceta()
    {
        using var context = CrearContexto();
        context.Recetas.Single(r => r.IdReceta == Noquis).PorcentajeEleccion = 40;
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var item = await servicio.ObtenerParaCarritoAsync(Noquis);

        Assert.Equal(40, item!.PorcentajeEleccion);
    }

    [Fact]
    public async Task Generar_SinEstimadoPropio_UsaElSugeridoPorElPorcentaje()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var item = ItemNoquis();
        item.PorcentajeEleccion = 50; // de 24 ingresaron: 12

        var resultado = await GenerarYEntregarAsync(context, servicio, Carrito(24, item));

        Assert.True(resultado.Ok);
        Assert.Equal(12, (await context.Comandas.SingleAsync()).Porciones);
        Assert.Equal(8.5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual); // 12 comensales: 1,5 kg
    }

    [Fact]
    public async Task Revisar_UsaElEstimadoDeLaReceta_ParaAvisarQueFaltaStock()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var noquis = ItemNoquis();
        noquis.Comensales = 120; // 120/6 × 0,625 = 12,5 kg y hay 10

        var revision = await servicio.RevisarAsync(Carrito(6, noquis));

        Assert.Single(revision.Faltantes);
    }

    [Fact]
    public async Task Generar_RecetaSinResponsablePropio_HeredaElDeLaPrincipal()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(
            Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        Assert.True(resultado.Ok);
        var comandas = await context.Comandas.ToListAsync();
        Assert.All(comandas, c => Assert.Equal(1, c.IdPersona)); // María López
    }

    [Fact]
    public async Task Generar_UnaRecetaVaAQuienCubreSuSector_AunqueEsaPersonaCubraOtrosMas()
    {
        using var context = CrearContexto();
        // Ana cubre la decoración y también el principal, pero María (cargada antes) ya cubre el principal
        var decoracion = context.Clasificaciones.Single(c => c.IdClasificacion == 2);
        var principal = context.Clasificaciones.Single(c => c.IdClasificacion == 1);
        context.Personas.Add(new Persona { IdPersona = 2, Nombre = "Ana", Apellido = "Ruiz", Sectores = [decoracion, principal] });
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        Assert.True(resultado.Ok);
        var comandas = await context.Comandas.Include(c => c.Receta).ToListAsync();
        Assert.Equal(1, comandas.Single(c => c.Receta.Codigo == "REC001").IdPersona);  // ñoquis: María, la primera del sector
        Assert.Equal(2, comandas.Single(c => c.Receta.Codigo == "REC002").IdPersona);  // decoración: Ana
    }

    [Fact]
    public async Task Generar_UnaPersonaConDosSectores_RecibeLasComandasDeLosDos()
    {
        using var context = CrearContexto();
        var decoracion = context.Clasificaciones.Single(c => c.IdClasificacion == 2);
        // María pasa a cubrir también la decoración
        context.Personas.Include(p => p.Sectores).Single(p => p.IdPersona == 1).Sectores.Add(decoracion);
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        Assert.True(resultado.Ok);
        Assert.All(await context.Comandas.ToListAsync(), c => Assert.Equal(1, c.IdPersona));
    }

    [Fact]
    public async Task ElCocineroPuedeElegirQuienHaceUnaReceta_YLaComandaQuedaASuNombre()
    {
        using var context = CrearContexto();
        context.Personas.Add(new Persona { IdPersona = 2, Nombre = "Ana", Apellido = "Ruiz" }); // sin sector
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var noquis = ItemNoquis();
        noquis.IdPersonaElegida = 2;
        var carrito = Carrito(6, noquis, ItemDecoracion());

        var responsables = await servicio.ResolverResponsablesAsync(carrito);

        Assert.True(responsables[Noquis].Elegido);
        Assert.Equal("Ana Ruiz", responsables[Noquis].Nombre);
        // La decoración no cambió: sigue con el responsable de siempre y no figura como elegida a mano
        Assert.False(responsables[Decoracion].Elegido);

        var resultado = await servicio.GenerarAsync(carrito, "u1");

        Assert.True(resultado.Ok);
        var comandas = await context.Comandas.Include(c => c.Receta).ToListAsync();
        Assert.Equal(2, comandas.Single(c => c.IdReceta == Noquis).IdPersona);
        Assert.Contains(resultado.Secciones, s => s.Receta == "Ñoquis" && s.Responsable == "Ana Ruiz");
    }

    [Fact]
    public async Task SinEleccion_ElResponsableEsElDelSector_YNoFiguraComoElegido()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var responsables = await servicio.ResolverResponsablesAsync(Carrito(6, ItemNoquis()));

        Assert.Equal("María López", responsables[Noquis].Nombre);
        Assert.False(responsables[Noquis].Elegido);
    }

    [Fact]
    public async Task UnResponsableElegidoQueYaNoExiste_SeIgnora_YVaElDelSector()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var noquis = ItemNoquis();
        noquis.IdPersonaElegida = 999;

        var responsables = await servicio.ResolverResponsablesAsync(Carrito(6, noquis));

        Assert.Equal("María López", responsables[Noquis].Nombre);
        Assert.False(responsables[Noquis].Elegido);
    }

    [Fact]
    public async Task LasOpcionesDeResponsable_SonTodasLasPersonasConSusSectores()
    {
        using var context = CrearContexto();
        context.Personas.Add(new Persona { IdPersona = 2, Nombre = "Ana", Apellido = "Ruiz" });
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var opciones = await servicio.ListarResponsablesPosiblesAsync();

        Assert.Equal(new[] { "María López", "Ana Ruiz" }.Order(), opciones.Select(o => o.Nombre).Order());
        Assert.Equal(new[] { 1 }, opciones.Single(o => o.IdPersona == 1).IdsSectores);
        Assert.Empty(opciones.Single(o => o.IdPersona == 2).IdsSectores);
    }

    [Fact]
    public async Task Sustitucion_ConsumeElReemplazoYNoElOriginal()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await GenerarYEntregarAsync(context, servicio,
            Carrito(6, ItemNoquis(new ModificacionCarrito
            {
                Tipo = TipoModificacion.Sustitucion,
                IdIngredienteOriginal = Harina,
                IdIngredienteReemplazo = Integral,
                Cantidad = null // hereda la cantidad de la receta escalada
            })));

        Assert.True(resultado.Ok);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);      // intacta
        Assert.Equal(4.375m, (await context.Ingredientes.FindAsync(Integral))!.StockActual); // 5 − 0,625

        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(Integral, movimiento.IdIngrediente);
        Assert.Equal(0.625m, movimiento.Cantidad);
    }

    [Fact]
    public async Task Eliminacion_NoDescuentaEseIngrediente()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await GenerarYEntregarAsync(context, servicio,
            Carrito(6, ItemNoquis(new ModificacionCarrito
            {
                Tipo = TipoModificacion.Eliminacion,
                IdIngredienteOriginal = Harina
            })));

        Assert.True(resultado.Ok);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Empty(context.MovimientosStock);
        Assert.Single(context.Modificaciones);
    }

    [Fact]
    public async Task Adicion_DescuentaLaCantidadIndicadaParaLaComanda()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await GenerarYEntregarAsync(context, servicio,
            Carrito(6, ItemNoquis(new ModificacionCarrito
            {
                Tipo = TipoModificacion.Adicion,
                IdIngredienteReemplazo = Perejil,
                Cantidad = 1.5m // total para toda la comanda
            })));

        Assert.True(resultado.Ok);
        Assert.Equal(2.5m, (await context.Ingredientes.FindAsync(Perejil))!.StockActual); // 4 − 1,5
        Assert.Equal(9.375m, (await context.Ingredientes.FindAsync(Harina))!.StockActual); // sigue la receta
    }

    [Fact]
    public async Task Generar_SinStockSuficiente_IgualCreaElBorrador()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        // 6 comensales → 0,625 kg; 200 comensales → 20,83 kg y solo hay 10. Es un borrador: la
        // mercadería puede llegar antes de entregarla, y el que decide es el control al entregar
        var resultado = await servicio.GenerarAsync(Carrito(200, ItemNoquis()), "u1");

        Assert.True(resultado.Ok);
        Assert.Single(context.Comandas);
        Assert.Empty(context.MovimientosStock);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Generar_CarritoVacioOComensalesInvalidos_Falla()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var vacio = await servicio.GenerarAsync(Carrito(6), "u1");
        var sinComensales = await servicio.GenerarAsync(Carrito(0, ItemNoquis()), "u1");

        Assert.False(vacio.Ok);
        Assert.False(sinComensales.Ok);
        Assert.Empty(context.Comandas);
    }

    [Fact]
    public async Task Generar_SinNingunResponsable_Falla()
    {
        using var context = CrearContexto();
        context.Personas.RemoveRange(context.Personas);
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis()), "u1");

        Assert.False(resultado.Ok);
        Assert.Contains("responsable", resultado.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(context.Comandas);
    }

    [Fact]
    public async Task Generar_ArmaLasSeccionesDelPdfConIngredientesModificados()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(
            Carrito(6, ItemNoquis(new ModificacionCarrito
            {
                Tipo = TipoModificacion.Sustitucion,
                IdIngredienteOriginal = Harina,
                NombreOriginal = "Harina 000",
                IdIngredienteReemplazo = Integral,
                NombreReemplazo = "Harina integral"
            })), "u1");

        var seccion = Assert.Single(resultado.Secciones);
        Assert.Equal("Ñoquis", seccion.Receta);
        Assert.Equal("REC001", seccion.Codigo);
        Assert.Equal("María López", seccion.Responsable);

        // El PDF lleva el ingrediente ya sustituido...
        var ingrediente = Assert.Single(seccion.Ingredientes);
        Assert.Equal("Harina integral", ingrediente.Ingrediente);
        Assert.Equal(0.625m, ingrediente.Cantidad);

        // ...y el detalle de qué se cambió
        Assert.Contains("Sustituir Harina 000 por Harina integral", Assert.Single(seccion.Modificaciones));
    }

    [Fact]
    public async Task ObtenerIngredientesPreview_EscalaYMarcaSiNoAlcanza()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var alcanza = await servicio.ObtenerIngredientesPreviewAsync(Noquis, 12);
        var noAlcanza = await servicio.ObtenerIngredientesPreviewAsync(Noquis, 200);

        // La previsualización muestra lo que se va a descontar: 1,25 → 1,5
        Assert.Equal(1.5m, alcanza!.Ingredientes.Single().Cantidad);
        Assert.True(alcanza.Ingredientes.Single().Alcanza);
        Assert.False(noAlcanza!.Ingredientes.Single().Alcanza);
    }

    // ---------- Revisión previa ----------

    [Fact]
    public async Task Revisar_AvisaElFaltanteSinTocarNada()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        // 200 comensales sobre base 6 → 20,83 kg de harina y solo hay 10
        var revision = await servicio.RevisarAsync(Carrito(200, ItemNoquis()));
        var faltante = Assert.Single(revision.Faltantes);
        Assert.Equal("Harina 000", faltante.Ingrediente);
        Assert.Equal(10m, faltante.Disponible);
        Assert.True(faltante.Necesario > faltante.Disponible);
        Assert.Empty(context.Comandas);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Revisar_ConStockSuficiente_NoAvisaFaltantes()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarAsync(Carrito(12, ItemNoquis()));
        Assert.Empty(revision.Faltantes);
    }

    [Fact]
    public async Task Revisar_SumaElMismoIngredienteEntreRecetas()
    {
        using var context = CrearContexto();
        // La guarnición también lleva harina: por separado alcanza, juntas no
        context.IngredientesReceta.Add(new IngredienteReceta
        {
            IdReceta = Decoracion,
            IdIngrediente = Harina,
            CantNeta = 0.5m,
            Rendimiento = 100m,
            CantBruta = 0.5m,
            IdUnidad = 1
        });
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        // 60 comensales: 6,25 kg de los ñoquis (redondean a 6,5) + 5 de la
        // guarnición = 11,5 > 10
        var soloNoquis = await servicio.RevisarAsync(Carrito(60, ItemNoquis()));
        var juntas = await servicio.RevisarAsync(Carrito(60, ItemNoquis(), ItemDecoracion()));
        Assert.Equal(11.5m, Assert.Single(juntas.Faltantes).Necesario);
    }

    [Fact]
    public async Task Revisar_CarritoVacio_NoAvisaNada()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarAsync(Carrito(200));
        Assert.Empty(revision.Incompletas);
    }

    [Fact]
    public async Task Revisar_MarcaLasRecetasIncompletasSinBloquear()
    {
        using var context = CrearContexto();
        // Los ñoquis quedan completos; la guarnición sigue sin procedimiento
        context.Procedimientos.Add(new Procedimiento
        {
            IdProcedimiento = 1,
            IdReceta = Noquis,
            NroPaso = 1,
            Descripcion = "Hervir hasta que floten."
        });
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarAsync(Carrito(6, ItemNoquis(), ItemDecoracion()));

        // Avisa, pero no impide generar: el faltante es lo único que bloquea
        var aviso = Assert.Single(revision.Incompletas);
        Assert.Contains("Guarnición", aviso);
        Assert.Contains("procedimiento", aviso);
    }

    [Fact]
    public async Task ListarCatalogo_BuscaTambienPorIngrediente()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var porIngrediente = await servicio.ListarCatalogoAsync("Perejil", null);
        var porNombre = await servicio.ListarCatalogoAsync("Ñoq", null);

        // La guarnición aparece por lo que lleva, y se aclara cuál fue
        var guarnicion = Assert.Single(porIngrediente);
        Assert.Equal("Guarnición", guarnicion.Nombre);
        Assert.Equal("Perejil", guarnicion.IngredienteCoincidente);

        // Cuando coincide por nombre no hace falta explicar nada
        Assert.Null(Assert.Single(porNombre).IngredienteCoincidente);
    }

    [Fact]
    public async Task ListarCatalogo_TraeLosConteosParaMarcarLasIncompletas()
    {
        using var context = CrearContexto();
        context.Procedimientos.Add(new Procedimiento
        {
            IdProcedimiento = 1,
            IdReceta = Noquis,
            NroPaso = 1,
            Descripcion = "Hervir hasta que floten."
        });
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var catalogo = await servicio.ListarCatalogoAsync(null, null);

        var noquis = catalogo.Single(r => r.IdReceta == Noquis);
        var guarnicion = catalogo.Single(r => r.IdReceta == Decoracion);

        Assert.True(noquis.Completa);
        Assert.False(guarnicion.Completa);
        Assert.Equal("No tiene procedimiento cargado", guarnicion.Advertencia);
    }

    [Fact]
    public async Task ListarCatalogo_SoloRecetasActivasYFiltraPorClasificacion()
    {
        using var context = CrearContexto();
        var receta = await context.Recetas.FindAsync(Decoracion);
        receta!.Activo = false;
        context.SaveChanges();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var todas = await servicio.ListarCatalogoAsync(null, null);
        var porSector = await servicio.ListarCatalogoAsync(null, 1);
        // InMemory compara respetando mayúsculas; contra SQL Server la búsqueda
        // además las ignora por la collation de la base
        var porTexto = await servicio.ListarCatalogoAsync("Ñoq", null);
        var sinResultados = await servicio.ListarCatalogoAsync("pizza", null);

        Assert.Single(todas); // la inactiva no aparece
        Assert.Single(porSector);
        Assert.Single(porTexto);
        Assert.Empty(sinResultados);
    }

    // ---------- Detalle de una comanda ya generada ----------
    // El detalle y la reimpresión muestran lo que se cocinó, guardado al generar la comanda.
    // Antes se recalculaban desde la receta: ignoraban las modificaciones y cambiaban si
    // después se editaba la receta.

    [Fact]
    public async Task Detalle_MuestraElReemplazoYNoElIngredienteSustituido()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var resultado = await servicio.GenerarAsync(
            Carrito(6, ItemNoquis(new ModificacionCarrito
            {
                Tipo = TipoModificacion.Sustitucion,
                IdIngredienteOriginal = Harina,
                IdIngredienteReemplazo = Integral
            })), "u1");

        var detalle = await servicio.ObtenerDetalleAsync(resultado.IdsComandas.Single());

        var ingrediente = Assert.Single(detalle!.Ingredientes);
        Assert.Equal("Harina integral", ingrediente.Ingrediente);
        Assert.Equal(0.625m, ingrediente.Cantidad);
        Assert.Equal("kg", ingrediente.Unidad);
    }

    [Fact]
    public async Task Detalle_IncluyeLoAgregadoYOmiteLoQuitado()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var resultado = await servicio.GenerarAsync(
            Carrito(6, ItemNoquis(
                new ModificacionCarrito { Tipo = TipoModificacion.Eliminacion, IdIngredienteOriginal = Harina },
                new ModificacionCarrito { Tipo = TipoModificacion.Adicion, IdIngredienteReemplazo = Perejil, Cantidad = 1.5m })),
            "u1");

        var detalle = await servicio.ObtenerDetalleAsync(resultado.IdsComandas.Single());

        var ingrediente = Assert.Single(detalle!.Ingredientes);
        Assert.Equal("Perejil", ingrediente.Ingrediente);
        Assert.Equal(1.5m, ingrediente.Cantidad);
    }

    [Fact]
    public async Task Detalle_NoCambiaAunqueDespuesSeEditeLaReceta()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        // 12 comensales: 1,25 kg de Harina, que redondea a 1,5
        var resultado = await servicio.GenerarAsync(Carrito(12, ItemNoquis()), "u1");

        // Después se edita la receta: más harina y un ingrediente nuevo
        var harinaDeLaReceta = await context.IngredientesReceta
            .SingleAsync(ir => ir.IdReceta == Noquis && ir.IdIngrediente == Harina);
        harinaDeLaReceta.CantBruta = 3m;
        context.IngredientesReceta.Add(new IngredienteReceta
        {
            IdReceta = Noquis, IdIngrediente = Perejil, CantNeta = 0.1m, Rendimiento = 100m, CantBruta = 0.1m, IdUnidad = 1
        });
        await context.SaveChangesAsync();

        var detalle = await servicio.ObtenerDetalleAsync(resultado.IdsComandas.Single());

        var ingrediente = Assert.Single(detalle!.Ingredientes);
        Assert.Equal("Harina 000", ingrediente.Ingrediente);
        Assert.Equal(1.5m, ingrediente.Cantidad);
    }

    [Fact]
    public async Task Generar_GuardaLosIngredientesDeCadaComandaPorSeparado()
    {
        using var context = CrearContexto();
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        var guardados = await context.IngredientesComanda.OrderBy(i => i.IdComanda).ToListAsync();
        Assert.Equal(2, guardados.Count);
        Assert.Equal(resultado.IdsComandas, guardados.Select(g => g.IdComanda));
        Assert.Equal(new[] { Harina, Perejil }, guardados.Select(g => g.IdIngrediente));
    }

    // ---------- Procedimiento de una comanda ya generada ----------
    // Igual que los ingredientes: se copia de la receta al generar la comanda.

    private static void CargarProcedimientoDeNoquis(ApplicationDbContext context)
    {
        context.Procedimientos.AddRange(
            new Procedimiento { IdReceta = Noquis, NroPaso = 1, Descripcion = "Hervir las papas." },
            new Procedimiento { IdReceta = Noquis, NroPaso = 2, Descripcion = "Sumar la harina y amasar." });
        context.SaveChanges();
    }

    [Fact]
    public async Task Detalle_MuestraElProcedimientoQueTeniaLaRecetaAlGenerar()
    {
        using var context = CrearContexto();
        CargarProcedimientoDeNoquis(context);
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());
        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis()), "u1");

        // Después se edita el procedimiento: cambia un paso, se quita otro y se suma uno
        var pasos = await context.Procedimientos.Where(p => p.IdReceta == Noquis).OrderBy(p => p.NroPaso).ToListAsync();
        pasos[0].Descripcion = "Hornear las papas.";
        context.Procedimientos.Remove(pasos[1]);
        context.Procedimientos.Add(new Procedimiento { IdReceta = Noquis, NroPaso = 3, Descripcion = "Servir con salsa." });
        await context.SaveChangesAsync();

        var detalle = await servicio.ObtenerDetalleAsync(resultado.IdsComandas.Single());

        Assert.Equal(
            new[] { (1, "Hervir las papas."), (2, "Sumar la harina y amasar.") },
            detalle!.Pasos.Select(p => (p.NroPaso, p.Descripcion)));
    }

    [Fact]
    public async Task Generar_CopiaACadaComandaElProcedimientoDeSuReceta()
    {
        using var context = CrearContexto();
        CargarProcedimientoDeNoquis(context);
        var servicio = new ComandaService(context, RelojDePrueba.Cualquiera());

        // La guarnición no tiene procedimiento cargado
        var resultado = await servicio.GenerarAsync(Carrito(6, ItemNoquis(), ItemDecoracion()), "u1");

        var deNoquis = await servicio.ObtenerDetalleAsync(resultado.IdsComandas[0]);
        var deGuarnicion = await servicio.ObtenerDetalleAsync(resultado.IdsComandas[1]);
        Assert.Equal(2, deNoquis!.Pasos.Count);
        Assert.Empty(deGuarnicion!.Pasos);
        Assert.Equal(2, await context.PasosComanda.CountAsync());
    }
}
