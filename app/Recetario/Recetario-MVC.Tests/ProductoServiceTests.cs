using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

public class ProductoServiceTests
{
    // Dos productos en Aderezos y una lavandina en Limpieza, fuera de recetas
    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(opciones);

        context.Unidades.Add(new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" });
        context.Rubros.AddRange(
            new Rubro { IdRubro = 1, Nombre = "Almacen", Orden = 1 },
            new Rubro { IdRubro = 2, Nombre = "Limpieza", Orden = 2 });
        context.Subrubros.AddRange(
            new Subrubro { IdSubrubro = 1, IdRubro = 1, Nombre = "Aderezos", Orden = 1 },
            new Subrubro { IdSubrubro = 2, IdRubro = 1, Nombre = "Condimentos", Orden = 2 },
            new Subrubro { IdSubrubro = 3, IdRubro = 2, Nombre = "Quimicos", Orden = 1 });
        context.Ingredientes.AddRange(
            new Ingrediente { IdIngrediente = 1, Codigo = "ING001", Descripcion = "Mayonesa", IdUnidad = 1, IdSubrubro = 1 },
            new Ingrediente { IdIngrediente = 2, Codigo = "ING002", Descripcion = "Ketchup", IdUnidad = 1, IdSubrubro = 1 },
            new Ingrediente { IdIngrediente = 3, Codigo = "ING003", Descripcion = "Lavandina", IdUnidad = 1, IdSubrubro = 3, UsaEnRecetas = false });
        context.Articulos.AddRange(
            new Articulo { IdArticulo = 1, IdIngrediente = 1, IdSubrubro = 1, Descripcion = "a", Marca = "Uno", Orden = 1 },
            new Articulo { IdArticulo = 2, IdIngrediente = 1, IdSubrubro = 1, Descripcion = "b", Marca = "Dos", Orden = 2 });
        context.SaveChanges();
        return context;
    }

    private static IngredienteService Ingredientes(ApplicationDbContext context) => new(context, RelojDePrueba.Cualquiera());

    private static ProductoService Crear(ApplicationDbContext context) => new(context, Ingredientes(context));

    private static ProductoFormViewModel Datos(int? subrubro, bool usa = true) => new()
    {
        IdIngrediente = 1,
        Codigo = "ING001",
        Descripcion = "Mayonesa",
        IdUnidad = 1,
        Deposito = Deposito.Bodega,
        IdSubrubro = subrubro,
        UsaEnRecetas = usa
    };

    [Fact]
    public async Task LaPagina_AbreElRubroDelPrimeroYSeFiltraPorSubrubro()
    {
        using var context = CrearContexto();

        var pagina = await Crear(context).ObtenerPaginaAsync(null, null, null, null);

        Assert.Equal(1, pagina.Rubro);
        Assert.Equal(["Ketchup", "Mayonesa"], pagina.Lista.Select(p => p.Nombre));
        Assert.Equal(3, pagina.Total);
        Assert.Empty((await Crear(context).ObtenerPaginaAsync(null, 1, 2, null)).Lista);
    }

    [Fact]
    public async Task LaBusqueda_MiraEnTodosLosRubros()
    {
        using var context = CrearContexto();

        var pagina = await Crear(context).ObtenerPaginaAsync("lavan", 1, null, null);

        Assert.Equal("Lavandina", Assert.Single(pagina.Lista).Nombre);
    }

    [Fact]
    public async Task CambiarDeSubrubro_LlevaLosArticulos()
    {
        using var context = CrearContexto();

        Assert.Null(await Crear(context).EditarAsync(Datos(2, usa: false)));

        var producto = await context.Ingredientes.Include(i => i.Articulos).FirstAsync(i => i.IdIngrediente == 1);
        Assert.Equal(2, producto.IdSubrubro);
        Assert.False(producto.UsaEnRecetas);
        Assert.All(producto.Articulos, a => Assert.Equal(2, a.IdSubrubro));
    }

    [Fact]
    public async Task UnArticuloNuevo_VaAlFinalDelSubrubroDelProducto()
    {
        using var context = CrearContexto();

        var error = await Crear(context).GuardarArticuloAsync(
            new ArticuloFormViewModel { IdIngrediente = 1, Marca = " Tres ", Envase = "Bolsa", Contenido = 2.9m });

        Assert.Null(error);
        var nuevo = await context.Articulos.SingleAsync(a => a.Marca == "Tres");
        Assert.Equal((1, 3, "Mayonesa - Tres"), (nuevo.IdSubrubro, nuevo.Orden, nuevo.Descripcion));
    }

    [Fact]
    public async Task HacerPrincipal_CambiaDeLugarConElQueLoEra()
    {
        using var context = CrearContexto();

        Assert.True(await Crear(context).HacerPrincipalAsync(2));

        var pagina = await Crear(context).ObtenerPaginaAsync(null, null, null, 1);
        Assert.Equal("Dos", pagina.Seleccionado!.Articulos.Single(a => a.Principal).Marca);
    }

    [Fact]
    public async Task Cocina_NoListaLoQueEstaFueraDeRecetas()
    {
        using var context = CrearContexto();

        var lista = await Ingredientes(context).ListarAsync(null, soloDeRecetas: true);

        Assert.DoesNotContain(lista, i => i.Descripcion == "Lavandina");
        Assert.Equal(3, (await Ingredientes(context).ListarAsync(null)).Count);
    }
}
