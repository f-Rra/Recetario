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
        var inventario = new InventarioViewModel
        {
            Deposito = Deposito.Camara,
            UltimoInventario = new DateOnly(2026, 11, 30),
            Ingredientes =
            [
                new() { IdIngrediente = 1, Ingrediente = "Apio", Unidad = "kg", Proveedor = Proveedor.Verduleria,
                        StockActual = 15m, Entro = 5m, Salio = 2m, Contado = 0.5m },
                new() { IdIngrediente = 2, Ingrediente = "Papas", Unidad = "kg", Proveedor = Proveedor.Verduleria,
                        StockActual = 120m, Entro = 30m, Salio = 10m, Contado = 120m },
                new() { IdIngrediente = 3, Ingrediente = "Bondiola", Unidad = "kg", Proveedor = Proveedor.Carnes,
                        StockActual = 4m, Entro = 8m, Salio = 12m }
            ]
        };
        var archivo = InventarioExcel.Generar(inventario, new DateOnly(2026, 12, 9));
        return new XLWorkbook(new MemoryStream(archivo)).Worksheet("Cámara");
    }

    [Fact]
    public void ElEncabezado_DiceElDepositoYLaFecha()
    {
        var hoja = Abrir();

        Assert.Equal("Inventario de cámara", hoja.Cell("A1").GetString());
        Assert.Equal(new DateTime(2026, 12, 9), hoja.Cell("B2").GetDateTime());
    }

    [Fact]
    public void LasColumnas_SonLasDeLaPantallaYElInicialLlevaLaFechaDelUltimoInventario()
    {
        var hoja = Abrir();

        string[] esperadas = ["Ingrediente", "Unidad", "Inicial 30/11", "+ Entró", "− Salió", "= Stock", "Contado", "Diferencia"];
        for (var i = 0; i < esperadas.Length; i++)
            Assert.Equal(esperadas[i], hoja.Cell(4, i + 1).GetString());
    }

    [Fact]
    public void LosIngredientes_VanAgrupadosPorProveedorConSusCantidadesComoNumeros()
    {
        var hoja = Abrir();

        Assert.Equal("Verdulería", hoja.Cell("A5").GetString());
        Assert.Equal("Apio", hoja.Cell("A6").GetString());
        Assert.Equal(XLDataType.Number, hoja.Cell("F6").DataType);
        Assert.Equal(12, hoja.Cell("C6").GetDouble());   // 15 − 5 + 2
        Assert.Equal(5, hoja.Cell("D6").GetDouble());
        Assert.Equal(2, hoja.Cell("E6").GetDouble());
        Assert.Equal(15, hoja.Cell("F6").GetDouble());
        Assert.Equal(0.5, hoja.Cell("G6").GetDouble());
        Assert.Equal(-14.5, hoja.Cell("H6").GetDouble());
        Assert.Equal("Carnes", hoja.Cell("A8").GetString());
    }

    [Fact]
    public void LoQueNoSeContó_QuedaVacioYNoEnCero()
    {
        var hoja = Abrir();

        Assert.Equal("Bondiola", hoja.Cell("A9").GetString());
        Assert.True(hoja.Cell("G9").IsEmpty());
        Assert.True(hoja.Cell("H9").IsEmpty());
        Assert.Equal(4, hoja.Cell("F9").GetDouble());
    }
}
