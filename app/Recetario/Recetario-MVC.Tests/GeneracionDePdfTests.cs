using System.Text;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Los números de una comanda se prueban en su servicio. Acá se prueba lo
// que ellos no tocan: que el PDF se dibuje de verdad, con tildes y con la letra de ñ, sin
// fallar por una tipografía o una librería que falte en la máquina donde corre.
public class GeneracionDePdfTests
{
    // La licencia se declara en Program.cs al arrancar la aplicación; los tests no pasan por ahí
    static GeneracionDePdfTests() =>
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private static void AssertEsUnPdf(byte[] contenido)
    {
        Assert.True(contenido.Length > 1000, "El PDF salió vacío o casi.");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(contenido, 0, 5));
    }

    [Fact]
    public void LaComanda_SeDibujaConUnaPaginaPorReceta()
    {
        var comanda = new ComandaPdfViewModel
        {
            Fecha = new DateOnly(2026, 12, 1),
            Usuario = "Cocina",
            Secciones =
            [
                UnaSeccion("Ñoquis de papa", "María López"),
                UnaSeccion("Milanesas a la napolitana", "José Ángel Peña")
            ]
        };

        AssertEsUnPdf(ComandaPdf.Generar(comanda));
    }

    [Fact]
    public void LaPlanillaDeInventario_SeDibujaPorProveedorConTildes()
    {
        var inventario = new InventarioViewModel
        {
            Deposito = RecetarioMVC.Models.Deposito.Camara,
            Ingredientes =
            [
                new() { Ingrediente = "Ají molido", Unidad = "kg", Proveedor = RecetarioMVC.Models.Proveedor.Verduleria },
                new() { Ingrediente = "Leche entera", Unidad = "L" }
            ]
        };

        AssertEsUnPdf(InventarioPdf.Generar(inventario, new DateTime(2026, 12, 20, 9, 0, 0)));
    }

    [Fact]
    public void LaReceta_SeDibujaConTildesYSinPasos()
    {
        var receta = new RecetaDetalleViewModel
        {
            Codigo = "REC001",
            Nombre = "Ñoquis de papa",
            Clasificacion = "Plato Principal",
            PorcionesBase = 10,
            Ingredientes = [new() { Ingrediente = "Papa", CantBruta = 2.5m, Unidad = "kg" }]
        };

        AssertEsUnPdf(RecetaPdf.Generar(receta, new DateTime(2026, 12, 1, 10, 0, 0)));
    }

    [Fact]
    public void LaReceta_VaciaTambienSeDibuja()
    {
        var receta = new RecetaDetalleViewModel { Codigo = "REC002", Nombre = "Flan", Clasificacion = "Postre", PorcionesBase = 8 };

        AssertEsUnPdf(RecetaPdf.Generar(receta, new DateTime(2026, 12, 1, 10, 0, 0)));
    }

    private static SeccionComandaPdf UnaSeccion(string receta, string responsable) => new()
    {
        Receta = receta,
        Codigo = "REC001",
        Sector = "Cocina caliente",
        Responsable = responsable,
        Ingredientes =
        [
            new() { Ingrediente = "Harina 000", Cantidad = 2.5m, Unidad = "kg" },
            new() { Ingrediente = "Huevo", Cantidad = 6, Unidad = "un" }
        ],
        Modificaciones = ["Sustituir Harina 000 por Harina integral"],
        Pasos = [new() { NroPaso = 1, Descripcion = "Hervir las papas con cáscara y pisarlas." }]
    };
}
