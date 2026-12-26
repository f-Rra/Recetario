using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace RecetarioMVC.Services.Pdf;

/// <summary>Paleta Southex y bloques comunes de los PDFs.</summary>
public static class EstiloPdf
{
    public const string Azul = "#1078B0";
    public const string AzulOscuro = "#0C5A85";
    public const string CelesteClaro = "#EAF3F9";
    public const string GrisTexto = "#2B3A45";
    public const string GrisSuave = "#6C7A85";

    // Segoe UI viene con Windows y no existe en Linux, donde corre el contenedor. Si la
    // primera no está, se prueba la siguiente: Liberation Sans es la que instala el
    // Dockerfile. Sin alternativas, el PDF dependía de lo que el sistema tuviera a mano.
    public static readonly string[] Tipografia = ["Segoe UI", "Liberation Sans", "Arial"];

    public static void Encabezado(IContainer contenedor, string titulo, string subtitulo)
    {
        contenedor.Column(columna =>
        {
            columna.Item().Row(fila =>
            {
                fila.RelativeItem().Column(c =>
                {
                    c.Item().Text(titulo).FontSize(22).Bold().FontColor(Azul);
                    c.Item().Text(subtitulo).FontSize(12).FontColor(GrisSuave);
                });
                fila.ConstantItem(150).AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text("Gestión Gastronómica").FontSize(15).Bold().FontColor(Azul);
                    c.Item().AlignRight().Text("GRUPO SOUTHEX").FontSize(8).FontColor(GrisSuave).LetterSpacing(0.1f);
                });
            });
            columna.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(Azul);
        });
    }

    public static IContainer CeldaEncabezado(IContainer celda) =>
        celda.Background(CelesteClaro).PaddingVertical(6).PaddingHorizontal(8)
             .DefaultTextStyle(t => t.SemiBold().FontSize(11.5f).FontColor(AzulOscuro));

    public static IContainer Celda(IContainer celda) =>
        celda.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3)
             .PaddingVertical(6).PaddingHorizontal(8)
             .DefaultTextStyle(t => t.FontSize(12).FontColor(GrisTexto));

    public static void PieDePagina(IContainer contenedor, DateTime generado)
    {
        contenedor.AlignCenter().Text(t =>
        {
            t.DefaultTextStyle(s => s.FontSize(9.5f).FontColor(GrisSuave));
            t.Span("Generado el ");
            t.Span($"{generado:dd/MM/yyyy HH:mm}");
            t.Span(" · Página ");
            t.CurrentPageNumber();
            t.Span(" de ");
            t.TotalPages();
        });
    }
}
