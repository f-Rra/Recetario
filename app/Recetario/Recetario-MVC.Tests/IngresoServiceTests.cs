using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Lo que se espera recibir cada día. No mueve el stock: eso pasa al controlar lo que llegó
public class IngresoServiceTests
{
    private const int Lechuga = 1;
    private const int Papas = 2;

    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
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
        Rubro = Rubro.Verduleria,
        Renglones = renglones.Select(r => new IngresoRenglon { IdIngrediente = r.Ingrediente, Cantidad = r.Cantidad }).ToList()
    };

    [Fact]
    public async Task Crear_GuardaLoEsperadoSinTocarElStock()
    {
        using var context = CrearContexto();

        var error = await Servicio(context).CrearAsync(Formulario((Lechuga, 10m), (Papas, 50m), (null, null)), "u1");

        Assert.Null(error);
        var ingreso = await context.Ingresos.Include(i => i.Detalles).SingleAsync();
        Assert.Equal(Rubro.Verduleria, ingreso.Rubro);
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
    public async Task Listar_VanDelMasNuevoAlMasViejo_YDejaAfueraLosDeHaceMasDeUnMes()
    {
        using var context = CrearContexto();
        context.AddRange(
            new Ingreso { Fecha = Hoy.AddDays(-45), Rubro = Rubro.Secos, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy.AddDays(-2), Rubro = Rubro.Carnes, UsuarioId = "u1" },
            new Ingreso { Fecha = Hoy.AddDays(1), Rubro = Rubro.Congelados, UsuarioId = "u1" });
        context.SaveChanges();

        var lista = await Servicio(context).ListarAsync();

        Assert.Equal([Rubro.Congelados, Rubro.Carnes], lista.Select(i => i.Rubro));
    }

    [Fact]
    public async Task Eliminar_SeLlevaSusRenglones()
    {
        using var context = CrearContexto();
        var servicio = Servicio(context);
        await servicio.CrearAsync(Formulario((Papas, 1m)), "u1");
        var id = (await context.Ingresos.SingleAsync()).IdIngreso;

        Assert.True(await servicio.EliminarAsync(id));
        Assert.Empty(context.Ingresos);
        Assert.Empty(context.IngresosDetalle);
        Assert.False(await servicio.EliminarAsync(id));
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

    [Theory]
    [InlineData("2026-12-07", Rubro.Verduleria)]   // lunes
    [InlineData("2026-12-08", Rubro.Secos)]        // martes
    [InlineData("2026-12-09", Rubro.Verduleria)]
    [InlineData("2026-12-10", Rubro.Secos)]
    [InlineData("2026-12-11", null)]               // viernes: sin rubro fijo
    public void ElRubroSugerido_SigueLosDiasDeCadaProveedor(string fecha, Rubro? esperado)
    {
        Assert.Equal(esperado, NombreRubro.DelDia(DateOnly.Parse(fecha)));
    }
}
