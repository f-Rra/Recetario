using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

public class StockServiceTests
{
    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new ApplicationDbContext(opciones);
        var unidad = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        context.AddRange(
            unidad,
            new Ingrediente
            {
                IdIngrediente = 1,
                Codigo = "ING001",
                Descripcion = "Harina 000",
                IdUnidad = 1,
                Unidad = unidad,
                StockActual = 10m
            },
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" });
        context.SaveChanges();
        return context;
    }

    private static MovimientoFormViewModel Movimiento(TipoMovimiento tipo, decimal cantidad) => new()
    {
        IdIngrediente = 1,
        Tipo = tipo,
        Cantidad = cantidad
    };

    [Fact]
    public async Task Entrada_SumaYAuditaConElUsuario()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Entrada, 5.5m), "u1");

        Assert.Null(error);
        Assert.Equal(15.5m, (await context.Ingredientes.SingleAsync()).StockActual);
        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(TipoMovimiento.Entrada, movimiento.Tipo);
        Assert.Equal("u1", movimiento.UsuarioId);
    }

    [Fact]
    public async Task Salida_RestaDelStock()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 4m), "u1");

        Assert.Null(error);
        Assert.Equal(6m, (await context.Ingredientes.SingleAsync()).StockActual);
    }

    [Fact]
    public async Task Salida_PorTodoElStock_LoDejaEnCero()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 10m), "u1");

        Assert.Null(error);
        Assert.Equal(0m, (await context.Ingredientes.SingleAsync()).StockActual);
    }

    [Fact]
    public async Task Salida_MayorAlStock_SeRechazaSinTocarNada()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        // Hay 10 y se quieren sacar 12: antes el stock quedaba en -2
        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 12m), "u1");

        Assert.NotNull(error);
        Assert.Contains("12 kg", error);
        Assert.Contains("10 kg", error);
        Assert.Equal(10m, (await context.Ingredientes.SingleAsync()).StockActual);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Ajuste_SeteaElStockAlValorContado()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        // Semántica del trigger viejo: "conté y hay 3,25"
        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Ajuste, 3.25m), "u1");

        Assert.Null(error);
        Assert.Equal(3.25m, (await context.Ingredientes.SingleAsync()).StockActual);
    }

    [Fact]
    public async Task Ajuste_ACero_EsValido()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var error = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Ajuste, 0m), "u1");

        Assert.Null(error);
        Assert.Equal(0m, (await context.Ingredientes.SingleAsync()).StockActual);
    }

    // La base en memoria no aplica las restricciones de la tabla, así que el test de arriba
    // pasaba aunque SQL Server rechazara el movimiento con cantidad cero. Este mira la regla
    // que se le manda a la base: tiene que dejar pasar el cero solo cuando es un ajuste.
    [Fact]
    public void RestriccionDeCantidad_AdmiteCeroSoloEnElAjuste()
    {
        using var context = CrearContexto();

        // Las restricciones solo están en el modelo de diseño, el que usan las migraciones
        var modelo = context.GetService<IDesignTimeModel>().Model;
        var restriccion = modelo.FindEntityType(typeof(MovimientoStock))!
            .GetCheckConstraints()
            .Single(c => c.Name == "CK_MovimientosStock_Cantidad");

        Assert.Equal(3, (int)TipoMovimiento.Ajuste);
        Assert.Equal("Cantidad > 0 OR (Tipo = 3 AND Cantidad = 0)", restriccion.Sql);
    }

    [Fact]
    public async Task Inventario_ContarCero_DejaElStockEnCero()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var ajustados = await servicio.GuardarInventarioAsync(Deposito.Bodega, new List<InventarioItem>
        {
            new() { IdIngrediente = 1, Contado = 0m }
        }, "u1");

        Assert.Equal(1, ajustados);
        Assert.Equal(0m, (await context.Ingredientes.SingleAsync()).StockActual);
        Assert.Equal(0m, (await context.MovimientosStock.SingleAsync()).Cantidad);
    }

    [Fact]
    public async Task CantidadCeroEnEntradaOSalida_FallaSinTocarNada()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var errorEntrada = await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Entrada, 0m), "u1");
        var errorInexistente = await servicio.RegistrarMovimientoAsync(new MovimientoFormViewModel
        {
            IdIngrediente = 99,
            Tipo = TipoMovimiento.Entrada,
            Cantidad = 1m
        }, "u1");

        Assert.NotNull(errorEntrada);
        Assert.NotNull(errorInexistente);
        Assert.Equal(10m, (await context.Ingredientes.SingleAsync()).StockActual);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task ContarPorTipo_CuentaCadaTipoConLosFiltros()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());
        await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Entrada, 1m), "u1");
        await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 2m), "u1");
        await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 3m), "u1");

        var conteos = await servicio.ContarPorTipoAsync(1, null, null);
        var deOtro = await servicio.ContarPorTipoAsync(99, null, null);

        Assert.Equal(1, conteos[TipoMovimiento.Entrada]);
        Assert.Equal(2, conteos[TipoMovimiento.Salida]);
        Assert.Empty(deOtro);
    }

    [Fact]
    public async Task Historial_FiltraPorIngredienteYTipo()
    {
        using var context = CrearContexto();
        context.Ingredientes.Add(new Ingrediente
        {
            IdIngrediente = 2,
            Codigo = "ING002",
            Descripcion = "Aceite",
            IdUnidad = 1,
            StockActual = 5m
        });
        context.SaveChanges();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());
        await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Entrada, 1m), "u1");
        await servicio.RegistrarMovimientoAsync(Movimiento(TipoMovimiento.Salida, 2m), "u1");
        await servicio.RegistrarMovimientoAsync(new MovimientoFormViewModel
        {
            IdIngrediente = 2,
            Tipo = TipoMovimiento.Entrada,
            Cantidad = 3m
        }, "u1");

        var todos = await servicio.HistorialAsync(null, null, null, null, 1);
        var soloHarina = await servicio.HistorialAsync(1, null, null, null, 1);
        var soloEntradas = await servicio.HistorialAsync(null, TipoMovimiento.Entrada, null, null, 1);

        // El total cuenta lo filtrado, no lo que entró en la página
        Assert.Equal(3, todos.Total);
        Assert.Equal(2, soloHarina.Total);
        Assert.All(soloHarina.Items, m => Assert.Equal("Harina 000", m.Ingrediente));
        Assert.Equal(2, soloEntradas.Total);
        Assert.All(soloEntradas.Items, m => Assert.Equal(TipoMovimiento.Entrada, m.Tipo));
    }

    // ---------- Inventario por depósito ----------

    /// <summary>Agrega un refrigerado, para tener uno en cada depósito.</summary>
    private static void AgregarIngredienteDeCamara(ApplicationDbContext context)
    {
        context.Ingredientes.Add(new Ingrediente
        {
            IdIngrediente = 2,
            Codigo = "ING002",
            Descripcion = "Leche",
            IdUnidad = 1,
            Deposito = Deposito.Camara,
            StockActual = 20m
        });
        context.SaveChanges();
    }

    private static void AgregarMovimiento(ApplicationDbContext context, TipoMovimiento tipo, decimal cantidad, DateTime fecha)
    {
        context.MovimientosStock.Add(new MovimientoStock
        {
            IdIngrediente = 1, Tipo = tipo, Cantidad = cantidad, IdUnidad = 1, Fecha = fecha, UsuarioId = "u1"
        });
        context.SaveChanges();
    }

    [Fact]
    public async Task Inventario_SinInventarioPrevio_CuentaLoMovidoEnLosUltimos30Dias()
    {
        using var context = CrearContexto();
        var reloj = RelojDePrueba.EnArgentina(2026, 12, 20, 9, 0);
        var hoy = reloj.GetLocalNow().DateTime;
        AgregarMovimiento(context, TipoMovimiento.Entrada, 40m, hoy.AddDays(-45)); // muy viejo: no entra
        AgregarMovimiento(context, TipoMovimiento.Entrada, 8m, hoy.AddDays(-10));
        AgregarMovimiento(context, TipoMovimiento.Salida, 3m, hoy.AddDays(-2));
        var servicio = new StockService(context, reloj);

        var inventario = await servicio.ObtenerInventarioAsync(Deposito.Bodega);

        var harina = Assert.Single(inventario.Ingredientes);
        Assert.Null(inventario.UltimoInventario);
        Assert.Equal(8m, harina.Entro);
        Assert.Equal(3m, harina.Salio);
        // El stock de hoy es 10: antes de esos dos movimientos había 5
        Assert.Equal(5m, harina.Inicial);
        Assert.Equal(2, harina.Movimientos.Count);
    }

    [Fact]
    public async Task Inventario_ConUnoPrevio_CuentaSoloLoMovidoDespues()
    {
        using var context = CrearContexto();
        var reloj = RelojDePrueba.EnArgentina(2026, 12, 20, 9, 0);
        var hoy = reloj.GetLocalNow().DateTime;
        context.Inventarios.Add(new InventarioRealizado
        {
            Deposito = Deposito.Bodega, Fecha = hoy.AddDays(-20), UsuarioId = "u1", Contados = 1
        });
        context.SaveChanges();
        AgregarMovimiento(context, TipoMovimiento.Salida, 6m, hoy.AddDays(-25)); // antes del inventario
        AgregarMovimiento(context, TipoMovimiento.Entrada, 4m, hoy.AddDays(-5));
        var servicio = new StockService(context, reloj);

        var inventario = await servicio.ObtenerInventarioAsync(Deposito.Bodega);

        var harina = Assert.Single(inventario.Ingredientes);
        Assert.Equal(DateOnly.FromDateTime(hoy.AddDays(-20)), inventario.UltimoInventario);
        Assert.Equal(4m, harina.Entro);
        Assert.Equal(0m, harina.Salio);
        Assert.Equal(6m, harina.Inicial);
    }

    [Fact]
    public async Task Inventario_ElDeUnDeposito_NoCambiaLaVentanaDelOtro()
    {
        using var context = CrearContexto();
        AgregarIngredienteDeCamara(context);
        var reloj = RelojDePrueba.EnArgentina(2026, 12, 20, 9, 0);
        context.Inventarios.Add(new InventarioRealizado
        {
            Deposito = Deposito.Camara, Fecha = reloj.GetLocalNow().DateTime.AddDays(-1), UsuarioId = "u1"
        });
        context.SaveChanges();
        var servicio = new StockService(context, reloj);

        var bodega = await servicio.ObtenerInventarioAsync(Deposito.Bodega);

        Assert.Null(bodega.UltimoInventario);
    }

    [Fact]
    public async Task Inventario_AlGuardar_QuedaRegistradoAunqueTodoCoincida()
    {
        using var context = CrearContexto();
        var reloj = RelojDePrueba.EnArgentina(2026, 12, 20, 9, 0);
        var servicio = new StockService(context, reloj);

        await servicio.GuardarInventarioAsync(Deposito.Bodega, [new() { IdIngrediente = 1, Contado = 10m }], "u1");

        var inventario = await context.Inventarios.SingleAsync();
        Assert.Equal(Deposito.Bodega, inventario.Deposito);
        Assert.Equal(1, inventario.Contados);
        Assert.Equal(0, inventario.Ajustados);
        Assert.Equal("u1", inventario.UsuarioId);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Inventario_AlGuardar_ContarLoQueSeHizoEmpiezaDeCeroElPeriodo()
    {
        using var context = CrearContexto();
        var reloj = RelojDePrueba.EnArgentina(2026, 12, 20, 9, 0);
        var servicio = new StockService(context, reloj);
        await servicio.GuardarInventarioAsync(Deposito.Bodega, [new() { IdIngrediente = 1, Contado = 7m }], "u1");

        var inventario = await servicio.ObtenerInventarioAsync(Deposito.Bodega);

        var harina = Assert.Single(inventario.Ingredientes);
        Assert.Equal(1, (await context.Inventarios.SingleAsync()).Ajustados);
        // El ajuste del propio inventario no cuenta como lo que entró o salió
        Assert.Equal(0m, harina.Entro);
        Assert.Equal(0m, harina.Salio);
        Assert.Equal(7m, harina.Inicial);
    }

    [Fact]
    public async Task Inventario_TraeSoloLosIngredientesDelDeposito()
    {
        using var context = CrearContexto();
        AgregarIngredienteDeCamara(context);
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var bodega = await servicio.ObtenerInventarioAsync(Deposito.Bodega);
        var camara = await servicio.ObtenerInventarioAsync(Deposito.Camara);

        Assert.Equal("Harina 000", Assert.Single(bodega.Ingredientes).Ingrediente);
        Assert.Equal("Leche", Assert.Single(camara.Ingredientes).Ingrediente);
    }

    [Fact]
    public async Task Inventario_AjustaSoloLoContadoYDejaElRestoIntacto()
    {
        using var context = CrearContexto();
        AgregarIngredienteDeCamara(context);
        context.Ingredientes.Add(new Ingrediente
        {
            IdIngrediente = 3,
            Codigo = "ING003",
            Descripcion = "Arroz",
            IdUnidad = 1,
            Deposito = Deposito.Bodega,
            StockActual = 8m
        });
        context.SaveChanges();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var ajustados = await servicio.GuardarInventarioAsync(Deposito.Bodega, new List<InventarioItem>
        {
            new() { IdIngrediente = 1, Contado = 7.5m },  // se contó: cambia
            new() { IdIngrediente = 3, Contado = null }   // no se contó: no se toca
        }, "u1");

        Assert.Equal(1, ajustados);
        Assert.Equal(7.5m, (await context.Ingredientes.FindAsync(1))!.StockActual);
        Assert.Equal(8m, (await context.Ingredientes.FindAsync(3))!.StockActual);
        Assert.Equal(20m, (await context.Ingredientes.FindAsync(2))!.StockActual); // el de cámara
    }

    [Fact]
    public async Task Inventario_LoQueYaCoincide_NoGeneraMovimiento()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        // El stock del escenario base es 10: contar 10 no es un ajuste
        var ajustados = await servicio.GuardarInventarioAsync(Deposito.Bodega, new List<InventarioItem>
        {
            new() { IdIngrediente = 1, Contado = 10m }
        }, "u1");

        Assert.Equal(0, ajustados);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Inventario_RegistraCadaDiferenciaComoAjusteConSuObservacion()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        await servicio.GuardarInventarioAsync(Deposito.Bodega, new List<InventarioItem>
        {
            new() { IdIngrediente = 1, Contado = 3m }
        }, "u1");

        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(TipoMovimiento.Ajuste, movimiento.Tipo);
        Assert.Equal(3m, movimiento.Cantidad);
        Assert.Equal("Inventario de bodega", movimiento.Observaciones);
        Assert.Equal("u1", movimiento.UsuarioId);
    }

    [Fact]
    public async Task Inventario_NoAjustaIngredientesDeOtroDeposito()
    {
        using var context = CrearContexto();
        AgregarIngredienteDeCamara(context);
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        // Se manda el de cámara pero se está contando bodega
        var ajustados = await servicio.GuardarInventarioAsync(Deposito.Bodega, new List<InventarioItem>
        {
            new() { IdIngrediente = 2, Contado = 1m }
        }, "u1");

        Assert.Equal(0, ajustados);
        Assert.Equal(20m, (await context.Ingredientes.FindAsync(2))!.StockActual);
    }

    [Fact]
    public async Task Revisar_MuestraLaDiferenciaSinTocarElStock()
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarInventarioAsync(Deposito.Bodega, [new() { IdIngrediente = 1, Contado = 8m }]);

        var item = Assert.Single(revision.Ingredientes);
        Assert.Equal(10m, item.StockActual);
        Assert.Equal(-2m, item.Diferencia);
        Assert.Equal(10m, (await context.Ingredientes.FindAsync(1))!.StockActual);
        Assert.Empty(context.MovimientosStock);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1.0)]
    public async Task Revisar_LoQueNoSeContoNoEntra(double? contado)
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarInventarioAsync(
            Deposito.Bodega, [new() { IdIngrediente = 1, Contado = (decimal?)contado }]);

        Assert.Empty(revision.Ingredientes);
    }

    [Fact]
    public async Task Revisar_NoTraeIngredientesDeOtroDeposito()
    {
        using var context = CrearContexto();
        AgregarIngredienteDeCamara(context);
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());

        var revision = await servicio.RevisarInventarioAsync(Deposito.Bodega, [new() { IdIngrediente = 2, Contado = 1m }]);

        Assert.Empty(revision.Ingredientes);
    }

    [Theory]
    [InlineData(10, false)]   // el stock sigue siendo el que se mostró
    [InlineData(12, true)]    // se movió entre la revisión y la confirmación
    public async Task Revisar_AvisaSiElStockCambioDesdeQueSeMostro(int stockVisto, bool cambio)
    {
        using var context = CrearContexto();
        var servicio = new StockService(context, RelojDePrueba.Cualquiera());
        var vistos = new List<InventarioItem> { new() { IdIngrediente = 1, StockActual = stockVisto, Contado = 8m } };

        var revision = await servicio.RevisarInventarioAsync(Deposito.Bodega, vistos);

        Assert.Equal(cambio, revision.ElStockCambio(vistos));
    }

    [Fact]
    public async Task AltaDeIngredienteConStockInicial_GeneraElMovimientoAuditado()
    {
        using var context = CrearContexto();
        var servicio = new IngredienteService(context, RelojDePrueba.Cualquiera());

        await servicio.CrearAsync(new IngredienteFormViewModel
        {
            Descripcion = "Tomate perita",
            IdUnidad = 1,
            Deposito = Deposito.Camara,
            StockActual = 7m,
            StockMinimo = 2m
        }, "u1");

        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(TipoMovimiento.Entrada, movimiento.Tipo);
        Assert.Equal(7m, movimiento.Cantidad);
        Assert.Equal("Stock inicial", movimiento.Observaciones);
        Assert.Equal("u1", movimiento.UsuarioId);
    }
}
