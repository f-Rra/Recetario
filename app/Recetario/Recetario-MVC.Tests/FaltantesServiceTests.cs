using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Qué se acaba en la semana según el menú, el stock y lo que se espera recibir.
// La ensalada (base 6) lleva 1,5 kg de lechuga: para 12 comensales son 3 kg.
public class FaltantesServiceTests
{
    private static readonly DateOnly Lunes = new(2026, 3, 9);
    private DateOnly Dia(int desdeElLunes) => Lunes.AddDays(desdeElLunes);

    private const int Lechuga = 1;
    private const int Ensalada = 1;

    private static ApplicationDbContext CrearContexto(decimal stock = 4m, int? porcentaje = null)
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var entrada = new Clasificacion { IdClasificacion = 1, Nombre = "Entrada" };
        context.AddRange(
            kg, entrada,
            new Ingrediente { IdIngrediente = Lechuga, Codigo = "ING001", Descripcion = "Lechuga", IdUnidad = 1, Unidad = kg, StockActual = stock },
            new Receta { IdReceta = Ensalada, Codigo = "REC001", Nombre = "Ensalada", IdClasificacion = 1, Clasificacion = entrada, PorcionesBase = 6, PorcentajeEleccion = porcentaje },
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" },
            new Persona { IdPersona = 1, Nombre = "María", Apellido = "López", Sectores = [entrada] });
        context.IngredientesReceta.Add(
            new IngredienteReceta { IdReceta = Ensalada, IdIngrediente = Lechuga, CantNeta = 1.2m, Rendimiento = 80m, CantBruta = 1.5m, IdUnidad = 1 });
        context.SaveChanges();
        return context;
    }

    private static FaltantesService Servicio(ApplicationDbContext context, int diaDeLaSemana = 0) =>
        new(context, RelojDePrueba.EnArgentina(2026, 3, 9 + diaDeLaSemana, 8, 0));

    private static void MenuEn(ApplicationDbContext context, params int[] dias)
    {
        foreach (var dia in dias)
            context.MenuItems.Add(new MenuItem { Fecha = Lunes.AddDays(dia), Fila = FilaMenu.Entrada, IdReceta = Ensalada });
        context.SaveChanges();
    }

    private static void IngresoEn(ApplicationDbContext context, int dia, decimal cantidad, bool controlado = false)
    {
        context.Ingresos.Add(new Ingreso
        {
            Fecha = Lunes.AddDays(dia), Rubro = Rubro.Verduleria, UsuarioId = "u1",
            FechaControl = controlado ? DateTime.Now : null,
            Detalles = [new IngresoDetalle { IdIngrediente = Lechuga, CantidadEsperada = cantidad, IdUnidad = 1 }]
        });
        context.SaveChanges();
    }

    [Fact]
    public async Task SiElStockNoAlcanza_DiceDesdeQuéDiaYCuántoFalta()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);   // lunes y martes: 3 kg por día

        var resultado = await Servicio(context).CalcularAsync(Lunes, 12);

        var falta = Assert.Single(resultado.Faltantes);
        Assert.Equal(("Lechuga", Dia(1), 2m), (falta.Ingrediente, falta.Desde, falta.Falta));
        Assert.Null(falta.Ingreso);
        Assert.Equal(2, resultado.Platos);
    }

    [Fact]
    public async Task SiAlcanza_NoAvisaNada()
    {
        using var context = CrearContexto(stock: 6m);
        MenuEn(context, 0, 1);

        Assert.Empty((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);
    }

    [Fact]
    public async Task UnIngresoCargado_LlegaATiempoOMarcaCuandoLlega()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);
        IngresoEn(context, 2, 10m);   // el miércoles: tarde para el martes

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);

        Assert.Equal(new IngresoQueLoCubre(Dia(2), 10m), falta.Ingreso);

        // Si llega el lunes, no falta
        IngresoEn(context, 0, 10m);
        Assert.Empty((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);
    }

    [Fact]
    public async Task UnIngresoYaControlado_NoSumaDeNuevo()
    {
        using var context = CrearContexto(stock: 4m);   // el stock ya lo incluye
        MenuEn(context, 0, 1);
        IngresoEn(context, 0, 10m, controlado: true);

        Assert.Single((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);
    }

    [Fact]
    public async Task CadaRecetaTomaSuParteDeLaProyeccion()
    {
        using var context = CrearContexto(stock: 1m, porcentaje: 50);   // 6 de 12: 1,5 kg
        MenuEn(context, 0);

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);

        Assert.Equal(0.5m, falta.Falta);
    }

    [Fact]
    public async Task LoQueYaSeArmo_NoSeCuentaDosVeces()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);
        // El lunes ya se entregó (el stock ya bajó) y el martes está armado pero sin entregar
        foreach (var (dia, estado) in new[] { (0, EstadoComanda.Entregada), (1, EstadoComanda.Pendiente) })
            context.Comandas.Add(new Comanda
            {
                Fecha = Dia(dia), IdPersona = 1, IdReceta = Ensalada, Porciones = 12, UsuarioId = "u1", Estado = estado,
                Ingredientes = [new IngredienteComanda { IdIngrediente = Lechuga, Cantidad = 3m, IdUnidad = 1 }]
            });
        context.SaveChanges();

        // Lunes no cuenta; martes pide 3 de los 4 que hay
        Assert.Empty((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);
    }

    [Fact]
    public async Task LosDiasQueYaPasaron_NoCuentan()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);   // lunes y martes

        var resultado = await Servicio(context, diaDeLaSemana: 2).CalcularAsync(Lunes, 12);   // hoy es miércoles

        Assert.Empty(resultado.Faltantes);
        Assert.Equal(0, resultado.Platos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task SinProyeccion_NoCalcula(int comensales)
    {
        using var context = CrearContexto(stock: 0m);
        MenuEn(context, 0);

        var resultado = await Servicio(context).CalcularAsync(Lunes, comensales);

        Assert.Equal(0, resultado.Comensales);
        Assert.Empty(resultado.Faltantes);
    }

    [Theory]
    [InlineData(Rubro.Verduleria, "2026-03-11", true)]   // desde el martes: el miércoles, un día tarde
    [InlineData(Rubro.Secos, "2026-03-10", true)]        // el martes mismo
    [InlineData(Rubro.Carnes, null, false)]              // sin día fijo
    [InlineData(null, null, false)]                      // sin rubro
    public async Task SinIngresoCargado_DiceCuandoSuelePasarElProveedor(Rubro? rubro, string? esperado, bool hay)
    {
        using var context = CrearContexto(stock: 4m);
        (await context.Ingredientes.FindAsync(Lechuga))!.Rubro = rubro;
        context.SaveChanges();
        MenuEn(context, 0, 1);   // falta desde el martes

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes);

        Assert.Equal(hay, falta.Habitual is not null);
        if (hay)
            Assert.Equal((rubro, DateOnly.Parse(esperado!)), (falta.Habitual!.Rubro, falta.Habitual.Fecha));
    }

    [Fact]
    public async Task ConIngresoCargado_NoSeMuestraLoHabitual()
    {
        using var context = CrearContexto(stock: 4m);
        (await context.Ingredientes.FindAsync(Lechuga))!.Rubro = Rubro.Verduleria;
        context.SaveChanges();
        MenuEn(context, 0, 1);
        IngresoEn(context, 2, 10m);

        Assert.Null(Assert.Single((await Servicio(context).CalcularAsync(Lunes, 12)).Faltantes).Habitual);
    }
}

