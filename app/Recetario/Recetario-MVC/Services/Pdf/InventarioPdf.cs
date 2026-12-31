using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services.Pdf;

/// <summary>
/// La planilla para contar a mano: los ingredientes del depósito por proveedor, con un casillero en
/// blanco. Va a ciegas: no dice cuánto hay según el sistema, para que se cuente lo que se ve y no
/// lo que debería haber.
/// </summary>
public static class InventarioPdf
{
    public static byte[] Generar(InventarioViewModel inventario, DateTime generado) =>
        Documento(inventario, generado).GeneratePdf();

    public static IDocument Documento(InventarioViewModel inventario, DateTime generado) =>
        Document.Create(doc => doc.Page(pagina =>
        {
            pagina.Size(PageSizes.A4);
            pagina.Margin(36);
            pagina.DefaultTextStyle(t => t.FontFamily(EstiloPdf.Tipografia).FontSize(11).FontColor(EstiloPdf.GrisTexto));

            pagina.Header().Element(e => Encabezado(e, inventario));
            pagina.Content().PaddingVertical(12).Element(e => Tabla(e, inventario));
            pagina.Footer().Element(e => EstiloPdf.PieDePagina(e, generado));
        }));

    private static void Encabezado(IContainer contenedor, InventarioViewModel inventario)
    {
        contenedor.Column(columna =>
        {
            columna.Item().Element(e => EstiloPdf.Encabezado(e, "Planilla de inventario",
                NombreDeposito.De(inventario.Deposito)));

            columna.Item().PaddingTop(10).Row(fila =>
            {
                fila.RelativeItem().Text("Fecha: ______ / ______ / ____________");
                fila.RelativeItem().Text("Contó: ______________________________");
            });
        });
    }

    private static void Tabla(IContainer contenedor, InventarioViewModel inventario)
    {
        var grupos = inventario.Ingredientes
            .GroupBy(i => i.Proveedor)
            // Primero los proveedores con nombre; lo que no tiene proveedor, al final
            .OrderBy(g => g.Key is null)
            .ThenBy(g => g.Key is Proveedor.Carnes or Proveedor.Congelados)
            .ToList();

        contenedor.Table(tabla =>
        {
            tabla.ColumnsDefinition(c =>
            {
                c.RelativeColumn(6);
                c.RelativeColumn(1.2f);
                c.RelativeColumn(3);
            });

            tabla.Header(h =>
            {
                h.Cell().Element(EstiloPdf.CeldaEncabezado).Text("Ingrediente");
                h.Cell().Element(EstiloPdf.CeldaEncabezado).Text("Un.");
                h.Cell().Element(EstiloPdf.CeldaEncabezado).Text("Contado");
            });

            foreach (var grupo in grupos)
            {
                tabla.Cell().ColumnSpan(3).PaddingTop(8).PaddingBottom(2).PaddingHorizontal(8)
                    .Text(grupo.Key is { } proveedor ? NombreProveedor.De(proveedor) : "Sin proveedor")
                    .FontSize(9.5f).Bold().FontColor(EstiloPdf.AzulOscuro).LetterSpacing(0.08f);

                foreach (var item in grupo)
                {
                    tabla.Cell().Element(EstiloPdf.Celda).Text(item.Ingrediente).SemiBold();
                    tabla.Cell().Element(EstiloPdf.Celda).Text(item.Unidad);
                    // Raya para anotar a mano
                    tabla.Cell().Element(EstiloPdf.Celda).PaddingLeft(12).AlignBottom()
                        .LineHorizontal(0.75f).LineColor(EstiloPdf.GrisSuave);
                }
            }
        });
    }
}
