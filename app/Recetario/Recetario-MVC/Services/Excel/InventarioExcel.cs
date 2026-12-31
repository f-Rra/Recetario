using ClosedXML.Excel;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services.Excel;

/// <summary>
/// El inventario en una planilla, que es como trabaja el administrativo. Va una fila por cada
/// ingrediente del depósito, contado o no, con la cuenta del sistema (lo que había, lo que entró,
/// lo que salió) y las cantidades como números para poder sumar y filtrar.
/// </summary>
public static class InventarioExcel
{
    public const string TipoDeContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // La fila de los títulos de columna: arriba van el depósito y la fecha
    private const int FilaTitulos = 4;

    private static readonly XLColor Celeste = XLColor.FromHtml("#EAF3F9");

    public static byte[] Generar(InventarioViewModel inventario, DateOnly fecha)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add(NombreDeposito.De(inventario.Deposito));

        hoja.Cell(1, 1).Value = $"Inventario de {NombreDeposito.De(inventario.Deposito).ToLowerInvariant()}";
        hoja.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        hoja.Cell(2, 1).Value = "Fecha";
        hoja.Cell(2, 2).Value = fecha.ToDateTime(TimeOnly.MinValue);
        hoja.Cell(2, 2).Style.DateFormat.Format = "dd/MM/yyyy";

        var inicial = inventario.UltimoInventario is { } ultimo
            ? $"Inicial {ultimo:dd/MM}"
            : "Inicial";
        string[] titulos = ["Ingrediente", "Unidad", inicial, "+ Entró", "− Salió", "= Stock", "Contado", "Diferencia"];
        for (var i = 0; i < titulos.Length; i++)
            hoja.Cell(FilaTitulos, i + 1).Value = titulos[i];

        var grupos = inventario.Ingredientes
            .GroupBy(i => i.Proveedor)
            .OrderBy(g => g.Key is null)
            .ThenBy(g => g.Key is Proveedor.Carnes or Proveedor.Congelados);

        var fila = FilaTitulos;
        foreach (var grupo in grupos)
        {
            fila++;
            hoja.Cell(fila, 1).Value = grupo.Key is { } proveedor ? NombreProveedor.De(proveedor) : "Sin proveedor";
            hoja.Range(fila, 1, fila, titulos.Length).Style.Font.SetBold().Fill.SetBackgroundColor(Celeste);

            foreach (var item in grupo)
            {
                fila++;
                hoja.Cell(fila, 1).Value = item.Ingrediente;
                hoja.Cell(fila, 2).Value = item.Unidad;
                hoja.Cell(fila, 3).Value = item.Inicial;
                hoja.Cell(fila, 4).Value = item.Entro;
                hoja.Cell(fila, 5).Value = item.Salio;
                hoja.Cell(fila, 6).Value = item.StockActual;
                // Lo que no se contó queda vacío, no en cero
                if (item.Contado is { } contado)
                {
                    hoja.Cell(fila, 7).Value = contado;
                    hoja.Cell(fila, 8).Value = item.Diferencia;
                }
            }
        }

        hoja.Row(FilaTitulos).Style.Font.SetBold().Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#0C5A85"));
        hoja.SheetView.FreezeRows(FilaTitulos);

        // Anchos fijos: ajustarlos al contenido depende de las fuentes instaladas en el servidor
        double[] anchos = [34, 9, 15, 11, 11, 11, 12, 12];
        for (var i = 0; i < anchos.Length; i++)
            hoja.Column(i + 1).Width = anchos[i];

        using var salida = new MemoryStream();
        libro.SaveAs(salida);
        return salida.ToArray();
    }
}
