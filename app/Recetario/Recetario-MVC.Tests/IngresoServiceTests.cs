using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Lo que se espera recibir cada día y el control de lo que llega, que es lo que mueve el stock
public class IngresoServiceTests
{
    private const int Lechuga = 1;
    private const int Papas = 2;

    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            // La base en memoria no tiene transacciones; el servicio las usa
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        context.AddRange(
            kg,
            new Ingrediente { IdIngrediente = Lechuga, Codigo = "ING001", Descripcion = "Lechuga", IdUnidad = 1, Unidad = kg, StockActual = 3m },
            new Ingrediente { IdIngrediente = Papas, Codigo = "ING002", Descripcion = "Papas", IdUnidad = 1, Unidad = kg },
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" });
        context.SaveChanges();
        return context;
    }

    private static IngresoService Servicio(ApplicationDbContext context) => new(context, RelojDePrueba.Cualquiera());

    private static DateOnly Hoy => RelojDePrueba.Cualquiera().Hoy();

    private static IngresoFormViewModel Formulario(params (int? Ingrediente, decimal? Cantidad)[] renglones) => new()
    {
        Fecha = Hoy,
        Proveedor = Proveedor.Verduleria,
        Renglones = renglones.Select(r => new IngresoRenglon { IdIngrediente = r.Ingrediente, Cantidad = r.Cantidad }).ToList()
    };

    [Fact]
    public async Task Crear_GuardaLoEsperadoSinTocarElStock()
    {
        using var context = CrearContexto();

        var error = await Servicio(context).CrearAsync(Formulario((Lechuga, 10m), (Papas, 50m), (null, null)), "u1");

        Assert.Null(error);
        var ingreso = await context.Ingresos.Include(i => i.Detalles).SingleAsync();
        Assert.Equal(Proveedor.Verduleria, ingreso.Proveedor);
        Assert.Equal("u1", ingreso.UsuarioId);
        Assert.Equal(2, ingreso.Detalles.Count);
        Assert.Equal(3m, (await context.Ingredientes.FindAsync(Lechuga))!.StockActual);
        Assert.Empty(context.MovimientosStock);
    }

    [Fact]
    public async Task Crear_UnIngredienteRepetido_SeSuma()
    {
        using var context = CrearContexto();

        await Servicio(context).CrearAsync(Formulario((Papas, 20m), (Papas, 5.5m)), "u1");

        Assert.Equal(25.5m, (await context.IngresosDetalle.SingleAsync()).CantidadEsperada);
    }

    [Theory]
    [InlineData(null, null)]    // nada cargado
    [InlineData(Papas, null)]   // falta la cantidad
    [InlineData(null, 4)]       // falta el ingrediente
    [InlineData(Papas, 0)]
    [InlineData(Papas, -1)]
    [InlineData(999, 4)]        // no existe
    public async Task Crear_ConUnRenglonMalCargado_NoGuardaNada(int? ingrediente, int? cantidad)
    {
        using var context = CrearContexto();

        var error = await Servicio(context).CrearAsync(Formulario((ingrediente, cantidad)), "u1");

        Assert.NotNull(error);
        Assert.Empty(context.Ingresos);
    }

    [Fact]
    public async Task Crear_ParaUnDiaQueYaPaso_Falla()
    {
        using var context = CrearContexto();
        var formulario = Formulario((Papas, 1m));
        formulario.Fecha = Hoy.AddDays(-1);

        Assert.NotNull(await Servicio(context).CrearAsync(formulario, "u1"));
        Assert.Empty(context.Ingresos);
    }

    [Fact]
    public async Task Listar_DevuelveLasFechasPedidas_PorDiaYDentroDelDiaPorProveedor()
    {
        using var context = CrearContexto();
        context.AddRange(
            new Ingreso { Fecha = Hoy.AddDays(-45), Proveedor = Proveedor.Secos, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy, Proveedor = Proveedor.Congelados, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy, Proveedor = Proveedor.Verduleria, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy.AddDays(-2), Proveedor = Proveedor.Carnes, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy.AddDays(1), Proveedor = Proveedor.Secos, UsuarioId = "u1" });
        context.SaveChanges();

        var lista = await Servicio(context).ListarAsync(Hoy.AddDays(-2), Hoy);

        Assert.Equal([Proveedor.Carnes, Proveedor.Verduleria, Proveedor.Congelados], lista.Select(i => i.Proveedor));
    }

    [Fact]
    public void Estado_UnIngresoQueYaPasoYNadieControloEstaAtrasado()
    {
        var hoy = Hoy;

        Assert.Equal(EstadoIngreso.PorRecibir, new IngresoItem { Fecha = hoy }.EstadoAl(hoy));
        Assert.Equal(EstadoIngreso.PorRecibir, new IngresoItem { Fecha = hoy.AddDays(2) }.EstadoAl(hoy));
        Assert.Equal(EstadoIngreso.Atrasado, new IngresoItem { Fecha = hoy.AddDays(-1) }.EstadoAl(hoy));
    }

    [Fact]
    public void Estado_UnoControladoEsCompletoOConDiferencias_SinImportarLaFecha()
    {
        var hoy = Hoy;
        var completo = new IngresoItem
        {
            Fecha = hoy.AddDays(-3), FechaControl = DateTime.Now,
            Detalles = [new IngresoItemDetalle { CantidadEsperada = 5, CantidadRecibida = 5 }]
        };
        var faltante = new IngresoItem
        {
            Fecha = hoy.AddDays(-3), FechaControl = DateTime.Now,
            Detalles = [new IngresoItemDetalle { CantidadEsperada = 5, CantidadRecibida = 4 }]
        };

        Assert.Equal(EstadoIngreso.Completo, completo.EstadoAl(hoy));
        Assert.Equal(EstadoIngreso.ConDiferencias, faltante.EstadoAl(hoy));
    }

    [Fact]
    public async Task Eliminar_SeLlevaSusRenglones()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.CrearAsync(Formulario((Papas, 1m)), "u1");
        var id = (await context.Ingresos.SingleAsync()).IdIngreso;

        Assert.Null(await servicio.EliminarAsync(id));
        Assert.Empty(context.Ingresos);
        Assert.Empty(context.IngresosDetalle);
        Assert.NotNull(await servicio.EliminarAsync(id));
    }

    [Fact]
    public async Task UnIngredienteConIngresos_NoSePuedeEliminar()
    {
        using var context = CrearContexto();
        await Servicio(context).CrearAsync(Formulario((Papas, 1m)), "u1");

        var motivo = await new IngredienteService(context, RelojDePrueba.Cualquiera()).EliminarAsync(Papas);

        Assert.NotNull(motivo);
        Assert.NotNull(await context.Ingredientes.FindAsync(Papas));
    }

    // Carga un ingreso de 10 de lechuga y 50 de papas y devuelve sus renglones
    private static async Task<(int Id, int Lechuga, int Papas)> CargarAsync(ApplicationDbContext context)
    {
        await Servicio(context).CrearAsync(Formulario((Lechuga, 10m), (Papas, 50m)), "u1");
        var ingreso = await context.Ingresos.Include(i => i.Detalles).SingleAsync();
        return (ingreso.IdIngreso,
            ingreso.Detalles.Single(d => d.IdIngrediente == Lechuga).IdIngresoDetalle,
            ingreso.Detalles.Single(d => d.IdIngrediente == Papas).IdIngresoDetalle);
    }

    [Fact]
    public async Task Recibir_EntraAlStockLoQueLlegoDeVerdad()
    {
        using var context = CrearContexto();
        var (id, lechuga, papas) = await CargarAsync(context);

        var error = await Servicio(context).RecibirAsync(id, "u1",
            new Dictionary<int, decimal> { [lechuga] = 8.5m, [papas] = 0m });

        Assert.Null(error);
        Assert.Equal(11.5m, (await context.Ingredientes.FindAsync(Lechuga))!.StockActual);
        Assert.Equal(0m, (await context.Ingredientes.FindAsync(Papas))!.StockActual);

        // Lo que no vino no deja movimiento
        var movimiento = await context.MovimientosStock.SingleAsync();
        Assert.Equal(TipoMovimiento.Entrada, movimiento.Tipo);
        Assert.Equal(8.5m, movimiento.Cantidad);

        var item = (await Servicio(context).ListarAsync(Hoy, Hoy)).Single();
        Assert.True(item.Controlado);
        Assert.Equal(2, item.Diferencias);
        Assert.Equal([-1.5m, -50m], item.Detalles.Select(d => d.Diferencia!.Value));
    }

    [Fact]
    public async Task Recibir_DosVeces_NoCargaElStockDosVeces()
    {
        using var context = CrearContexto();
        var (id, lechuga, papas) = await CargarAsync(context);
        var recibido = new Dictionary<int, decimal> { [lechuga] = 10m, [papas] = 50m };
        await Servicio(context).RecibirAsync(id, "u1", recibido);

        var error = await Servicio(context).RecibirAsync(id, "u1", recibido);

        Assert.NotNull(error);
        Assert.Equal(13m, (await context.Ingredientes.FindAsync(Lechuga))!.StockActual);
        Assert.Equal(2, await context.MovimientosStock.CountAsync());
    }

    [Theory]
    [InlineData(false, 10)]   // falta un renglón
    [InlineData(true, -1)]    // cantidad negativa
    public async Task Recibir_MalInformado_NoCambiaNada(bool conPapas, int cantidad)
    {
        using var context = CrearContexto();
        var (id, lechuga, papas) = await CargarAsync(context);
        var recibido = new Dictionary<int, decimal> { [lechuga] = cantidad };
        if (conPapas)
            recibido[papas] = 5m;

        Assert.NotNull(await Servicio(context).RecibirAsync(id, "u1", recibido));
        Assert.Empty(context.MovimientosStock);
        Assert.Null((await context.Ingresos.SingleAsync()).FechaControl);
    }

    [Fact]
    public async Task UnIngresoControlado_NoSeEliminaNiVuelveAEsperarse()
    {
        using var context = CrearContexto();
        var (id, lechuga, papas) = await CargarAsync(context);
        Assert.Single(await Servicio(context).ListarPorRecibirAsync());

        await Servicio(context).RecibirAsync(id, "u1",
            new Dictionary<int, decimal> { [lechuga] = 10m, [papas] = 50m });

        Assert.Empty(await Servicio(context).ListarPorRecibirAsync());
        Assert.NotNull(await Servicio(context).EliminarAsync(id));
        Assert.Single(context.Ingresos);
    }

    [Fact]
    public async Task RecibidosHoy_MuestraLoControladoEnElDia()
    {
        using var context = CrearContexto();
        var (id, lechuga, papas) = await CargarAsync(context);
        Assert.Empty(await Servicio(context).ListarRecibidosHoyAsync());

        await Servicio(context).RecibirAsync(id, "u1",
            new Dictionary<int, decimal> { [lechuga] = 8m, [papas] = 0m });

        var recibido = Assert.Single(await Servicio(context).ListarRecibidosHoyAsync());
        Assert.Equal(new decimal?[] { 0m, 8m }, recibido.Detalles.Select(d => d.CantidadRecibida).Order());
    }

    [Fact]
    public async Task ParaRecibir_EstanLosDeHoyYLosAtrasados_NoLosQueVienen()
    {
        using var context = CrearContexto();
        context.AddRange(
            new Ingreso { Fecha = Hoy.AddDays(1), Proveedor = Proveedor.Secos, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy, Proveedor = Proveedor.Carnes, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy.AddDays(-1), Proveedor = Proveedor.Congelados, UsuarioId = "u1" });
        context.SaveChanges();

        var lista = await Servicio(context).ListarPorRecibirAsync();

        Assert.Equal([Proveedor.Congelados, Proveedor.Carnes], lista.Select(i => i.Proveedor));
    }

    [Theory]
    [InlineData("2026-12-07", Proveedor.Verduleria)]   // lunes
    [InlineData("2026-12-08", Proveedor.Secos)]        // martes
    [InlineData("2026-12-09", Proveedor.Verduleria)]
    [InlineData("2026-12-10", Proveedor.Secos)]
    [InlineData("2026-12-11", null)]               // viernes: sin proveedor fijo
    public void ElProveedorSugerido_SigueLosDiasDeCadaProveedor(string fecha, Proveedor? esperado)
    {
        Assert.Equal(esperado, NombreProveedor.DelDia(DateOnly.Parse(fecha)));
    }
}
