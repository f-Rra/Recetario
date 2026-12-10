using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// De pendiente a entregada (o anulada). El stock baja recién al entregar.
public class EntregaServiceTests
{
    private const int Noquis = 1;   // base 6, lleva 0,625 kg de Harina
    private const int Harina = 1;   // stock 10

    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var context = new ApplicationDbContext(opciones);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var principal = new Clasificacion { IdClasificacion = 1, Nombre = "Plato Principal" };
        context.AddRange(
            kg, principal,
            new Ingrediente { IdIngrediente = Harina, Codigo = "ING001", Descripcion = "Harina 000", IdUnidad = 1, Unidad = kg, StockActual = 10m },
            new Receta { IdReceta = Noquis, Codigo = "REC001", Nombre = "Ñoquis", IdClasificacion = 1, Clasificacion = principal, PorcionesBase = 6, Activo = true },
            new Persona { IdPersona = 1, Nombre = "María", Apellido = "López", Sectores = [principal] },
            new ApplicationUser { Id = "u1", Nombre = "Cocina", Apellido = "Test" });
        context.IngredientesReceta.Add(
            new IngredienteReceta { IdReceta = Noquis, IdIngrediente = Harina, CantNeta = 0.5m, Rendimiento = 80m, CantBruta = 0.625m, IdUnidad = 1 });
        context.SaveChanges();
        return context;
    }

    // Una comanda de ñoquis para 12 comensales: 1,25 kg de harina que redondean a 1,5
    private static async Task<int> ComandaAsync(ApplicationDbContext context, int comensales = 12)
    {
        var carrito = new CarritoComanda
        {
            Comensales = comensales,
            Items = [new CarritoItem { IdReceta = Noquis, Nombre = "Ñoquis", Clasificacion = "Plato Principal", IdClasificacion = 1, PorcionesBase = 6 }]
        };
        var resultado = await new ComandaService(context, RelojDePrueba.Cualquiera()).GenerarAsync(carrito, "u1");
        return Assert.Single(resultado.IdsComandas);
    }

    private static EntregaService Servicio(ApplicationDbContext context) =>
        new(context, RelojDePrueba.Cualquiera());

    [Fact]
    public async Task Entregar_DescuentaElStockYDejaUnMovimientoPorIngrediente()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);
        var servicio = Servicio(context);

        var resultado = await servicio.EntregarAsync(id, "u1");

        Assert.True(resultado.Ok);
        Assert.Equal(EstadoComanda.Entregada, (await context.Comandas.FindAsync(id))!.Estado);
        Assert.Equal(8.5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(TipoMovimiento.Salida, movimiento.Tipo);
        Assert.Equal(1.5m, movimiento.Cantidad);
        Assert.Equal($"Entrega comanda #{id}", movimiento.Observaciones);
    }

    [Fact]
    public async Task Entregar_DosVeces_NoDescuentaDeNuevo()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);
        var servicio = Servicio(context);
        await servicio.EntregarAsync(id, "u1");

        var segunda = await servicio.EntregarAsync(id, "u1");

        Assert.False(segunda.Ok);
        Assert.Equal(8.5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Single(context.MovimientosStock);
    }

    [Fact]
    public async Task Entregar_SinStockSuficiente_AvisaLosFaltantesYNoCambiaNada()
    {
        using var context = CrearContexto();
        // 200 comensales piden 20,83 kg (redondea a 21) y hay 10
        var id = await ComandaAsync(context, comensales: 200);
        var servicio = Servicio(context);

        var resultado = await servicio.EntregarAsync(id, "u1");

        Assert.False(resultado.Ok);
        var faltante = Assert.Single(resultado.Faltantes);
        Assert.Equal("Harina 000", faltante.Ingrediente);
        Assert.Equal(10m, faltante.Disponible);
        Assert.Equal(EstadoComanda.Pendiente, (await context.Comandas.FindAsync(id))!.Estado);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Entregar_SiLlegoMercaderiaDespuesDeArmarla_AlcanzaYEntrega()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context, comensales: 200);
        var servicio = Servicio(context);
        Assert.False((await servicio.EntregarAsync(id, "u1")).Ok);

        // Llegó el camión de la mañana
        (await context.Ingredientes.FindAsync(Harina))!.StockActual = 30m;
        await context.SaveChangesAsync();
        var resultado = await servicio.EntregarAsync(id, "u1");

        Assert.True(resultado.Ok);
        Assert.Equal(9m, (await context.Ingredientes.FindAsync(Harina))!.StockActual); // 30 − 21
    }

    private static async Task<(EntregaService Servicio, int Id, int Fila)> PendienteAsync(ApplicationDbContext context)
    {
        var id = await ComandaAsync(context);
        var servicio = Servicio(context);
        var fila = (await context.IngredientesComanda.SingleAsync(i => i.IdComanda == id)).IdIngredienteComanda;
        return (servicio, id, fila);
    }

    [Fact]
    public async Task Entregar_SinCantidades_RegistraLoPedidoComoEntregado()
    {
        using var context = CrearContexto();
        var (servicio, id, _) = await PendienteAsync(context);

        await servicio.EntregarAsync(id, "u1");

        Assert.Equal(1.5m, (await context.IngredientesComanda.SingleAsync()).CantidadEntregada);
    }

    [Fact]
    public async Task Entregar_ConOtraCantidad_DescuentaLoEntregadoYNoLoPedido()
    {
        using var context = CrearContexto();
        var (servicio, id, fila) = await PendienteAsync(context);

        // Se pidieron 1,5 kg pero la bodega entregó un envase de 2
        var resultado = await servicio.EntregarAsync(id, "u1", new Dictionary<int, decimal> { [fila] = 2m });

        Assert.True(resultado.Ok);
        Assert.Equal(8m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        var fila0 = await context.IngredientesComanda.SingleAsync();
        Assert.Equal(2m, fila0.CantidadEntregada);
        Assert.Equal(1.5m, fila0.Cantidad);
        Assert.Equal(2m, (await context.MovimientosStock.SingleAsync()).Cantidad);
    }

    [Fact]
    public async Task Entregar_ConCero_NoDescuentaNiDejaMovimiento()
    {
        using var context = CrearContexto();
        var (servicio, id, fila) = await PendienteAsync(context);

        var resultado = await servicio.EntregarAsync(id, "u1", new Dictionary<int, decimal> { [fila] = 0m });

        Assert.True(resultado.Ok);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Empty(context.MovimientosStock);
        Assert.Equal(0m, (await context.IngredientesComanda.SingleAsync()).CantidadEntregada);
        Assert.Equal(EstadoComanda.Entregada, (await context.Comandas.FindAsync(id))!.Estado);
    }

    [Fact]
    public async Task Entregar_ConCantidadNegativa_FallaYNoCambiaNada()
    {
        using var context = CrearContexto();
        var (servicio, id, fila) = await PendienteAsync(context);

        var resultado = await servicio.EntregarAsync(id, "u1", new Dictionary<int, decimal> { [fila] = -1m });

        Assert.False(resultado.Ok);
        Assert.Equal(EstadoComanda.Pendiente, (await context.Comandas.FindAsync(id))!.Estado);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
        Assert.Null((await context.IngredientesComanda.SingleAsync()).CantidadEntregada);
    }

    [Fact]
    public async Task Entregar_ConUnaFilaQueNoEsDeLaComanda_Falla()
    {
        using var context = CrearContexto();
        var (servicio, id, _) = await PendienteAsync(context);

        var resultado = await servicio.EntregarAsync(id, "u1", new Dictionary<int, decimal> { [9999] = 1m });

        Assert.False(resultado.Ok);
        Assert.Equal(EstadoComanda.Pendiente, (await context.Comandas.FindAsync(id))!.Estado);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Entregar_MasDeLoQueHayEnStock_FaltaPorLoEntregado()
    {
        using var context = CrearContexto();
        var (servicio, id, fila) = await PendienteAsync(context);

        // Lo pedido (1,5) alcanzaría, pero lo que se quiere entregar (11) no
        var resultado = await servicio.EntregarAsync(id, "u1", new Dictionary<int, decimal> { [fila] = 11m });

        Assert.False(resultado.Ok);
        Assert.Equal(11m, Assert.Single(resultado.Faltantes).Necesario);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Pendientes_TraeLasSinEntregar_ConSusIngredientesYElStock()
    {
        using var context = CrearContexto();
        var (servicio, entregada, _) = await PendienteAsync(context);
        await servicio.EntregarAsync(entregada, "u1");
        var id = await ComandaAsync(context);

        var bodega = await servicio.ObtenerPendientesAsync();

        var pendiente = Assert.Single(bodega.Pendientes);
        Assert.Equal(id, pendiente.IdComanda);
        Assert.Equal("Ñoquis", pendiente.Receta);
        var ingrediente = Assert.Single(pendiente.Ingredientes);
        Assert.Equal(1.5m, ingrediente.Cantidad);
        Assert.Equal(8.5m, ingrediente.Stock);
        Assert.True(ingrediente.Alcanza);
    }

    [Fact]
    public async Task Pendientes_UnaEntregadaSaleDeLaListaYSumaAlContador()
    {
        using var context = CrearContexto();
        var (servicio, id, _) = await PendienteAsync(context);
        await servicio.EntregarAsync(id, "u1");

        var bodega = await servicio.ObtenerPendientesAsync();

        Assert.Empty(bodega.Pendientes);
        Assert.Equal(1, bodega.YaEntregadas);
    }

    [Fact]
    public async Task Pendientes_ConEnvaseCerrado_SugiereElEnvaseEnteroYAvisaSiNoAlcanza()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);   // 1,5 kg de harina
        var servicio = Servicio(context);
        // Un bolsón de 25 kg: se pide 1,5 pero sale el bolsón entero, y hay 10 en stock
        (await context.Ingredientes.FindAsync(Harina))!.TamanoEnvase = 25m;
        await context.SaveChangesAsync();

        var ingrediente = Assert.Single((await servicio.ObtenerPendientesAsync()).Pendientes.Single().Ingredientes);

        Assert.Equal(1.5m, ingrediente.Cantidad);
        Assert.Equal(25m, ingrediente.Sugerida);
        Assert.False(ingrediente.Alcanza);
    }

    [Fact]
    public async Task Pendientes_AvisaCuandoElStockNoAlcanza()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context, comensales: 200);
        var servicio = Servicio(context);

        var ingrediente = Assert.Single((await servicio.ObtenerPendientesAsync()).Pendientes.Single().Ingredientes);

        Assert.False(ingrediente.Alcanza);
    }

    [Fact]
    public async Task Anular_UnaPendiente_LaBorraConSusIngredientesSinTocarElStock()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);

        var resultado = await Servicio(context).AnularAsync(id);

        Assert.True(resultado.Ok);
        Assert.Empty(context.Comandas);
        Assert.Empty(context.IngredientesComanda);
        Assert.Empty(context.MovimientosStock);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Anular_UnaEntregada_Falla()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);
        var servicio = Servicio(context);
        await servicio.EntregarAsync(id, "u1");

        var resultado = await servicio.AnularAsync(id);

        Assert.False(resultado.Ok);
        Assert.Single(context.Comandas);
    }

    [Fact]
    public async Task Anular_UnaQueNoExiste_Falla()
    {
        using var context = CrearContexto();

        Assert.False((await Servicio(context).AnularAsync(999)).Ok);
    }

    [Fact]
    public async Task Entregar_UnaQueNoExiste_Falla()
    {
        using var context = CrearContexto();

        Assert.False((await Servicio(context).EntregarAsync(999, "u1")).Ok);
    }

    // ---------- Sobrantes ----------

    private static Task<int> FilaAsync(ApplicationDbContext context, int idComanda) =>
        context.IngredientesComanda.Where(i => i.IdComanda == idComanda)
            .Select(i => i.IdIngredienteComanda).SingleAsync();

    [Fact]
    public async Task Entregar_DeMas_AnotaElSobranteEnLaEstanteria()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);   // pide 1,5 kg

        await Servicio(context).EntregarAsync(id, "u1",
            new Dictionary<int, decimal> { [await FilaAsync(context, id)] = 5m });

        var sobrante = await context.Sobrantes.SingleAsync();
        Assert.Equal(3.5m, sobrante.Cantidad);
        Assert.Equal(LugarSobrante.EstanteriaCocina, sobrante.Lugar);
        Assert.Equal(id, sobrante.IdComanda);
        // Salió todo del stock: el sobrante no es stock
        Assert.Equal(5m, (await context.Ingredientes.FindAsync(Harina))!.StockActual);
    }

    [Fact]
    public async Task Entregar_DeMas_EnUnPostre_QuedaEnPasteleria()
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);
        (await context.Clasificaciones.SingleAsync()).Nombre = "Postre";
        await context.SaveChangesAsync();

        await Servicio(context).EntregarAsync(id, "u1",
            new Dictionary<int, decimal> { [await FilaAsync(context, id)] = 2m });

        Assert.Equal(LugarSobrante.Pasteleria, (await context.Sobrantes.SingleAsync()).Lugar);
    }

    [Theory]
    [InlineData(1.5)]   // justo lo pedido
    [InlineData(1.0)]   // de menos
    public async Task Entregar_SinExceso_NoAnotaSobrante(double entregado)
    {
        using var context = CrearContexto();
        var id = await ComandaAsync(context);

        await Servicio(context).EntregarAsync(id, "u1",
            new Dictionary<int, decimal> { [await FilaAsync(context, id)] = (decimal)entregado });

        Assert.Empty(context.Sobrantes);
    }

    [Fact]
    public async Task LaBodega_VeLoQueYaHayEnLaCocina()
    {
        using var context = CrearContexto();
        var primera = await ComandaAsync(context);
        await Servicio(context).EntregarAsync(primera, "u1",
            new Dictionary<int, decimal> { [await FilaAsync(context, primera)] = 5m });
        await ComandaAsync(context);

        var pendiente = Assert.Single((await Servicio(context).ObtenerPendientesAsync()).Pendientes);

        var enCocina = Assert.Single(Assert.Single(pendiente.Ingredientes).EnCocina);
        Assert.Equal(3.5m, enCocina.Cantidad);
        Assert.Equal(LugarSobrante.EstanteriaCocina, enCocina.Lugar);
    }
}
