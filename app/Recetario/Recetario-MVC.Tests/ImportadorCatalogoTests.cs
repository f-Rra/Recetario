using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.Services.Catalogo;

namespace RecetarioMVC.Tests;

public class ImportadorCatalogoTests
{
    private static ApplicationDbContext CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(opciones);
        context.Unidades.AddRange(
            new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" },
            new Unidad { IdUnidad = 3, Nombre = "Litro", Abreviatura = "L" },
            new Unidad { IdUnidad = 4, Nombre = "Mililitro", Abreviatura = "ml" },
            new Unidad { IdUnidad = 5, Nombre = "Unidad", Abreviatura = "u" });
        context.SaveChanges();
        return context;
    }

    private static Task<ResumenImportacion> Importar(ApplicationDbContext context, params FilaCatalogo[] filas) =>
        new ImportadorCatalogo(context, new IngredienteService(context, RelojDePrueba.Cualquiera())).ImportarAsync(filas);

    private static FilaCatalogo Fila(
        string ingrediente = "Aceite", string polaris = "ACEITE X12", string rubro = "Almacen",
        string subrubro = "Aceites", string marca = "", string compra = "", string envase = "",
        string sueltas = "", string contenido = "", string medida = "") =>
        new(2, rubro, subrubro, ingrediente, polaris, "", marca, compra, envase, sueltas, contenido, medida);

    [Fact]
    public async Task Importar_CreaTodoEnElOrdenDelArchivo_ConElContenidoEnLaUnidadDelIngrediente()
    {
        using var context = CrearContexto();

        var resumen = await Importar(context,
            Fila(polaris: "A", envase: "Bidón", contenido: "5", medida: "L"),
            Fila(polaris: "B", envase: "Caja", sueltas: "12", contenido: "900", medida: "ml"),
            Fila("Harina", "H", subrubro: "Harinas", contenido: "25", medida: "kg"));

        Assert.Equal((1, 2, 2, 3), (resumen.RubrosNuevos, resumen.SubrubrosNuevos, resumen.IngredientesNuevos, resumen.ArticulosNuevos));
        var aceite = context.Ingredientes.Include(i => i.Articulos).Single(i => i.Descripcion == "Aceite");
        Assert.Equal((3, 0m, Deposito.Bodega), (aceite.IdUnidad, aceite.StockActual, aceite.Deposito));
        Assert.Equal([5m, 0.9m], aceite.Articulos.OrderBy(a => a.Orden).Select(a => a.Contenido!.Value));
        Assert.Equal(["Aceites", "Harinas"], context.Subrubros.OrderBy(s => s.Orden).Select(s => s.Nombre));
        Assert.Equal(["ING001", "ING002"], context.Ingredientes.OrderBy(i => i.Codigo).Select(i => i.Codigo));
    }

    [Fact]
    public async Task ImportarOtraVez_ActualizaSinDuplicar_YLoVacioNoBorra()
    {
        using var context = CrearContexto();
        await Importar(context, Fila(marca: "Marca A", envase: "Caja", contenido: "1", medida: "L"));

        // Se corrigen las tildes, se avisa que no se compra más y quedan celdas vacías
        var resumen = await Importar(context, Fila(rubro: "Almacén", compra: "No"));

        Assert.Equal((0, 0, 1), (resumen.IngredientesNuevos, resumen.ArticulosNuevos, resumen.ArticulosActualizados));
        Assert.Equal("Almacén", context.Rubros.Single().Nombre);
        var articulo = context.Articulos.Single();
        Assert.Equal(("Marca A", "Caja", 1m, false), (articulo.Marca, articulo.Envase, articulo.Contenido!.Value, articulo.Activo));
    }

    [Fact]
    public async Task SinMedida_QuedaEnUnidades_YSeCorrigeAlVolverAImportar()
    {
        using var context = CrearContexto();
        var resumen = await Importar(context, Fila());
        Assert.Equal(5, context.Ingredientes.Single().IdUnidad);
        Assert.Contains(resumen.Avisos, a => a.Contains("quedaron en unidades"));

        await Importar(context, Fila(contenido: "2", medida: "kg"));

        Assert.Equal(1, context.Ingredientes.Single().IdUnidad);
        Assert.Equal(2m, context.Articulos.Single().Contenido);
    }

    [Fact]
    public async Task ConStockCargado_NoCambiaLaUnidad_YAvisa()
    {
        using var context = CrearContexto();
        await Importar(context, Fila(medida: "kg", contenido: "1"));
        context.Ingredientes.Single().StockActual = 3;
        await context.SaveChangesAsync();

        var resumen = await Importar(context, Fila(medida: "L", contenido: "1"));

        Assert.Equal((1, 3m), (context.Ingredientes.Single().IdUnidad, context.Ingredientes.Single().StockActual));
        Assert.Equal(2, resumen.Avisos.Count);
    }

    [Fact]
    public async Task DosRenglonesIguales_SonDosArticulos_YLosIncompletosSeSaltean()
    {
        using var context = CrearContexto();

        var resumen = await Importar(context, Fila(), Fila(), Fila(ingrediente: ""));
        await Importar(context, Fila(), Fila());

        Assert.Equal(2, context.Articulos.Count());
        Assert.Contains(resumen.Avisos, a => a.Contains("no se cargó"));
    }

    [Fact]
    public void LeerCsv_RespetaComillasYPulgadas()
    {
        var filas = LectorCatalogo.LeerCsv("\uFEFFRubro;Subrubro;Ingrediente;Marca\r\nA;B;Caño 2\";\"x; \"\"y\"\"\"\r\n");

        Assert.Equal(("Caño 2\"", "x; \"y\""), (filas[0].Ingrediente, filas[0].Marca));
    }

    [Fact]
    public void LeerExcel_BuscaLasColumnasPorTitulo_EIgnoraLasFormulas()
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Completar");
        hoja.Cell("A1").InsertData(new[] { new[] { "Estado", "Ingrediente", "Rubro", "Subrubro", "¿De cuánto es cada uno?" } });
        hoja.Cell("A2").FormulaA1 = "1+1";
        hoja.Cell("B2").Value = "Aceite";
        hoja.Cell("C2").Value = "Almacén";
        hoja.Cell("D2").Value = "Aceites";
        hoja.Cell("E2").Value = 0.9;
        using var archivo = new MemoryStream();
        libro.SaveAs(archivo);
        archivo.Position = 0;

        var fila = Assert.Single(LectorCatalogo.LeerExcel(archivo));

        Assert.Equal(("Almacén", "Aceite", "0.9"), (fila.Rubro, fila.Ingrediente, fila.Contenido));
    }
}
