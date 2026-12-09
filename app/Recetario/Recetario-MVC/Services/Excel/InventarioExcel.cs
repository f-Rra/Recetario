using ClosedXML.Excel;
using RecetarioMVC.Helpers;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services.Excel;

/// <summary>
/// El inventario en una planilla, que es como trabaja el administrativo. Va una fila por cada
/// ingrediente contado, coincida o no, con las cantidades como números para poder sumar y filtrar.
/// </summary>
public static class InventarioExcel
{
    public const string TipoDeContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // La fila de los títulos de columna: arriba van el depósito y la fecha
    private const int FilaTitulos = 4;

    public static byte[] Generar(InventarioViewModel revision, DateOnly fecha)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Inventario");

        hoja.Cell(1, 1).Value = $"Inventario de {NombreDeposito.De(revision.Deposito).ToLowerInvariant()}";
        hoja.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        hoja.Cell(2, 1).Value = "Fecha";
        hoja.Cell(2, 2).Value = fecha.ToDateTime(TimeOnly.MinValue);
        hoja.Cell(2, 2).Style.DateFormat.Format = "dd/MM/yyyy";

        string[] titulos = ["Código", "Ingrediente", "Unidad", "Según el sistema", "Contado", "Diferencia"];
        for (var i = 0; i < titulos.Length; i++)
            hoja.Cell(FilaTitulos, i + 1).Value = titulos[i];

        var fila = FilaTitulos;
        foreach (var item in revision.Ingredientes)
        {
            fila++;
            hoja.Cell(fila, 1).Value = item.Codigo;
            hoja.Cell(fila, 2).Value = item.Ingrediente;
            hoja.Cell(fila, 3).Value = item.Unidad;
            hoja.Cell(fila, 4).Value = item.StockActual;
            hoja.Cell(fila, 5).Value = item.Contado;
            hoja.Cell(fila, 6).Value = item.Diferencia;
        }

        var tabla = hoja.Range(FilaTitulos, 1, fila, titulos.Length);
        tabla.SetAutoFilter();
        hoja.Row(FilaTitulos).Style.Font.SetBold();
        hoja.SheetView.FreezeRows(FilaTitulos);

        // Anchos fijos: ajustarlos al contenido depende de las fuentes instaladas en el servidor
        double[] anchos = [12, 34, 9, 18, 12, 12];
        for (var i = 0; i < anchos.Length; i++)
            hoja.Column(i + 1).Width = anchos[i];

        using var salida = new MemoryStream();
        libro.SaveAs(salida);
        return salida.ToArray();
    }
}
