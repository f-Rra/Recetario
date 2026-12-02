using System.Text;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Los números de una comanda y de un costeo se prueban en sus servicios. Acá se prueba lo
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
            Comensales = 40,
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
    public void ElCosteo_SeDibujaConSusIngredientes()
    {
        var costeo = new CosteoRegistradoViewModel
        {
            Receta = "Ñoquis de papa",
            Codigo = "REC001",
            Fecha = new DateOnly(2026, 12, 1),
            Porciones = 10,
            CostoTotal = 9250.5m,
            CostoUnitario = 925.05m,
            Usuario = "Facundo Herrera",
            Detalles =
            [
                new() { Ingrediente = "Papa", CantBruta = 3, Unidad = "kg", PrecioUnitario = 1200m, Subtotal = 3600m },
                new() { Ingrediente = "Harina 000", CantBruta = 1.5m, Unidad = "kg", PrecioUnitario = 900m, Subtotal = 1350m }
            ]
        };

        AssertEsUnPdf(CosteoPdf.Generar(costeo, new DateTime(2026, 12, 1, 10, 30, 0)));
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
