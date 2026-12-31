using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Qué se acaba en la semana según el menú, el stock y lo que se espera recibir.
// La ensalada (base 6) lleva 1,5 kg de lechuga: 12 porciones son 3 kg.
// La semana anterior se hicieron 12 de cada día, que es lo que se toma como estimado.
public class FaltantesServiceTests
{
    private static readonly DateOnly Lunes = new(2026, 3, 9);
    private DateOnly Dia(int desdeElLunes) => Lunes.AddDays(desdeElLunes);

    private const int Lechuga = 1;
    private const int Ensalada = 1;

    private static ApplicationDbContext CrearContexto(decimal stock = 4m, bool conHistorial = true)
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        var entrada = new Clasificacion { IdClasificacion = 1, Nombre = "Entrada" };
        context.AddRange(
            kg, entrada,
            new Ingrediente { IdIngrediente = Lechuga, Codigo = "ING001", Descripcion = "Lechuga", IdUnidad = 1, Unidad = kg, StockActual = stock },
            new Receta { IdReceta = Ensalada, Codigo = "REC001", Nombre = "Ensalada", IdClasificacion = 1, Clasificacion = entrada, PorcionesBase = 6 },
            new ApplicationUser { Id = "u1", Nombre = "Admin", Apellido = "Test" },
            new Persona { IdPersona = 1, Nombre = "María", Apellido = "López", Sectores = [entrada] });
        context.IngredientesReceta.Add(
            new IngredienteReceta { IdReceta = Ensalada, IdIngrediente = Lechuga, CantNeta = 1.2m, Rendimiento = 80m, CantBruta = 1.5m, IdUnidad = 1 });
        // Lunes, martes y viernes de la semana anterior
        if (conHistorial)
            foreach (var dia in new[] { -7, -6, -3 })
                context.Comandas.Add(Cocinada(Lunes.AddDays(dia), 12));
        context.SaveChanges();
        return context;
    }

    private static Comanda Cocinada(DateOnly fecha, int porciones) => new()
    {
        Fecha = fecha, IdPersona = 1, IdReceta = Ensalada, Porciones = porciones, UsuarioId = "u1", Estado = EstadoComanda.Entregada
    };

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
            Fecha = Lunes.AddDays(dia), Proveedor = Proveedor.Verduleria, UsuarioId = "u1",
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

        var resultado = await Servicio(context).CalcularAsync(Lunes);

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

        Assert.Empty((await Servicio(context).CalcularAsync(Lunes)).Faltantes);
    }

    [Fact]
    public async Task UnIngresoCargado_LlegaATiempoOMarcaCuandoLlega()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);
        IngresoEn(context, 2, 10m);   // el miércoles: tarde para el martes

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes)).Faltantes);

        Assert.Equal(new IngresoQueLoCubre(Dia(2), 10m), falta.Ingreso);

        // Si llega el lunes, no falta
        IngresoEn(context, 0, 10m);
        Assert.Empty((await Servicio(context).CalcularAsync(Lunes)).Faltantes);
    }

    [Fact]
    public async Task UnIngresoYaControlado_NoSumaDeNuevo()
    {
        using var context = CrearContexto(stock: 4m);   // el stock ya lo incluye
        MenuEn(context, 0, 1);
        IngresoEn(context, 0, 10m, controlado: true);

        Assert.Single((await Servicio(context).CalcularAsync(Lunes)).Faltantes);
    }

    [Fact]
    public async Task UsaLasPorcionesDeLaUltimaVezEnUnDiaParecido()
    {
        using var context = CrearContexto(stock: 1m);
        context.Comandas.Add(Cocinada(Lunes.AddDays(-5), 6));   // el miércoles pasado: es como un lunes
        context.SaveChanges();
        MenuEn(context, 0);

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes)).Faltantes);

        Assert.Equal(0.5m, falta.Falta);   // 6 porciones son 1,5 kg
    }

    [Fact]
    public async Task UnPlatoSinCantidad_NoSeAdivina_YSeAvisa()
    {
        using var context = CrearContexto(stock: 0m, conHistorial: false);
        MenuEn(context, 0);

        var resultado = await Servicio(context).CalcularAsync(Lunes);

        Assert.Empty(resultado.Faltantes);
        Assert.Equal(new PlatoSinCantidad(Lunes, "Ensalada"), Assert.Single(resultado.SinCantidad));
        Assert.Equal(1, resultado.Platos);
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
        Assert.Empty((await Servicio(context).CalcularAsync(Lunes)).Faltantes);
    }

    [Fact]
    public async Task LosDiasQueYaPasaron_NoCuentan()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);   // lunes y martes

        var resultado = await Servicio(context, diaDeLaSemana: 2).CalcularAsync(Lunes);   // hoy es miércoles

        Assert.Empty(resultado.Faltantes);
        Assert.Equal(0, resultado.Platos);
    }

    [Theory]
    [InlineData(Proveedor.Verduleria, "2026-03-11", true)]   // desde el martes: el miércoles, un día tarde
    [InlineData(Proveedor.Secos, "2026-03-10", true)]        // el martes mismo
    [InlineData(Proveedor.Carnes, null, false)]              // sin día fijo
    [InlineData(null, null, false)]                      // sin proveedor
    public async Task SinIngresoCargado_DiceCuandoSuelePasarElProveedor(Proveedor? proveedor, string? esperado, bool hay)
    {
        using var context = CrearContexto(stock: 4m);
        (await context.Ingredientes.FindAsync(Lechuga))!.Proveedor = proveedor;
        context.SaveChanges();
        MenuEn(context, 0, 1);   // falta desde el martes

        var falta = Assert.Single((await Servicio(context).CalcularAsync(Lunes)).Faltantes);

        Assert.Equal(hay, falta.Habitual is not null);
        if (hay)
            Assert.Equal((proveedor, DateOnly.Parse(esperado!)), (falta.Habitual!.Proveedor, falta.Habitual.Fecha));
    }

    [Fact]
    public async Task ConIngresoCargado_NoSeMuestraLoHabitual()
    {
        using var context = CrearContexto(stock: 4m);
        (await context.Ingredientes.FindAsync(Lechuga))!.Proveedor = Proveedor.Verduleria;
        context.SaveChanges();
        MenuEn(context, 0, 1);
        IngresoEn(context, 2, 10m);

        Assert.Null(Assert.Single((await Servicio(context).CalcularAsync(Lunes)).Faltantes).Habitual);
    }

    [Fact]
    public async Task MarcaLosPlatosDesdeElDiaEnQueNoAlcanza()
    {
        using var context = CrearContexto(stock: 4m);
        MenuEn(context, 0, 1);   // el lunes alcanza; el martes ya no

        var resultado = await Servicio(context).CalcularAsync(Lunes);

        Assert.Equal((Dia(1), Ensalada), Assert.Single(resultado.Afectados));
    }
}
