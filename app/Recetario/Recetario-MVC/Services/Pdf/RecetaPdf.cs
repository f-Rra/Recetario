using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RecetarioMVC.Helpers;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services.Pdf;

/// <summary>
/// La receta tal cual está cargada: ingredientes para las porciones base y
/// procedimiento, en una hoja para llevar a la cocina.
/// </summary>
public static class RecetaPdf
{
    public static byte[] Generar(RecetaDetalleViewModel receta, DateTime generado)
    {
        return Document.Create(doc =>
        {
            doc.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(40);
                pagina.DefaultTextStyle(t => t.FontFamily(EstiloPdf.Tipografia).FontSize(12).FontColor(EstiloPdf.GrisTexto));

                pagina.Header().Element(e => EstiloPdf.Encabezado(e,
                    receta.Nombre,
                    $"{receta.Codigo} · {receta.Clasificacion} · {receta.PorcionesBase} porciones"));

                pagina.Content().PaddingVertical(16).Element(e => Contenido(e, receta));

                pagina.Footer().Element(e => EstiloPdf.PieDePagina(e, generado));
            });
        }).GeneratePdf();
    }

    private static void Contenido(IContainer contenedor, RecetaDetalleViewModel receta)
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(14);

            if (receta.Ingredientes.Count > 0)
            {
                columna.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(4);
                        c.RelativeColumn(2);
                    });

                    tabla.Header(h =>
                    {
                        h.Cell().Element(EstiloPdf.CeldaEncabezado).Text("Ingredientes");
                        h.Cell().Element(EstiloPdf.CeldaEncabezado).AlignRight().Text("Cantidades");
                    });

                    foreach (var ing in receta.Ingredientes)
                    {
                        tabla.Cell().Element(EstiloPdf.Celda).Text(ing.Ingrediente);
                        tabla.Cell().Element(EstiloPdf.Celda).AlignRight()
                            .Text(FormatoCantidad.Formatear(ing.CantBruta, ing.Unidad));
                    }
                });
            }

            if (receta.Pasos.Count > 0)
            {
                columna.Item().Text("Procedimiento").FontSize(14).Bold().FontColor(EstiloPdf.AzulOscuro);
                foreach (var paso in receta.Pasos)
                {
                    columna.Item().PaddingLeft(6).Row(fila =>
                    {
                        fila.ConstantItem(22).Text($"{paso.NroPaso}.").SemiBold().FontColor(EstiloPdf.Azul);
                        fila.RelativeItem().Text(paso.Descripcion);
                    });
                }
            }

            if (receta.Ingredientes.Count == 0 && receta.Pasos.Count == 0)
                columna.Item().Text("Esta receta todavía no tiene ingredientes ni procedimiento.")
                    .FontColor(EstiloPdf.GrisSuave);
        });
    }
}
