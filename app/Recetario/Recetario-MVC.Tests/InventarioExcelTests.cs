using ClosedXML.Excel;
using RecetarioMVC.Models;
using RecetarioMVC.Services.Excel;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Se abre el archivo generado y se leen las celdas: que se genere no alcanza
public class InventarioExcelTests
{
    private static IXLWorksheet Abrir()
    {
        var revision = new InventarioViewModel
        {
            Deposito = Deposito.Camara,
            Ingredientes =
            [
                new() { IdIngrediente = 1, Codigo = "ING001", Ingrediente = "Apio", Unidad = "kg", StockActual = 15m, Contado = 0.5m },
                new() { IdIngrediente = 2, Codigo = "ING002", Ingrediente = "Huevos", Unidad = "u", StockActual = 120m, Contado = 120m }
            ]
        };
        var archivo = InventarioExcel.Generar(revision, new DateOnly(2026, 12, 9));
        return new XLWorkbook(new MemoryStream(archivo)).Worksheet("Inventario");
    }

    [Fact]
    public void ElEncabezado_DiceElDepositoYLaFecha()
    {
        var hoja = Abrir();

        Assert.Equal("Inventario de cámara", hoja.Cell("A1").GetString());
        Assert.Equal(new DateTime(2026, 12, 9), hoja.Cell("B2").GetDateTime());
    }

    [Fact]
    public void CadaIngredienteContado_VaConSusCantidadesComoNumeros()
    {
        var hoja = Abrir();

        Assert.Equal("Código", hoja.Cell("A4").GetString());
        Assert.Equal("Apio", hoja.Cell("B5").GetString());
        Assert.Equal(XLDataType.Number, hoja.Cell("D5").DataType);
        Assert.Equal(15, hoja.Cell("D5").GetDouble());
        Assert.Equal(0.5, hoja.Cell("E5").GetDouble());
        Assert.Equal(-14.5, hoja.Cell("F5").GetDouble());
    }

    [Fact]
    public void LoQueCoincide_TambienVa_ConDiferenciaCero()
    {
        var hoja = Abrir();

        Assert.Equal("Huevos", hoja.Cell("B6").GetString());
        Assert.Equal(0, hoja.Cell("F6").GetDouble());
        Assert.True(hoja.Cell("B7").IsEmpty());
    }
}
