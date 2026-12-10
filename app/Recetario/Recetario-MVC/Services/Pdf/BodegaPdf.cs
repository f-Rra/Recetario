using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services.Pdf;

/// <summary>
/// La hoja del bodeguero: lo que hay que entregar, sumado por sector y por depósito, sin
/// procedimiento y con una columna en blanco para anotar. Una hoja (o más) por día.
/// </summary>
public static class BodegaPdf
{
    public record Dia(DateOnly Fecha, List<Sector> Sectores);
    public record Sector(string Nombre, List<string> Recetas, List<Deposito> Depositos);
    public record Deposito(Models.Deposito Cual, List<Renglon> Renglones);

    /// <param name="Pide">Lo que suman las comandas del sector.</param>
    /// <param name="Entregar">Lo mismo llevado a envases cerrados, si el ingrediente tiene.</param>
    public record Renglon(string Ingrediente, string Unidad, decimal Pide, decimal Entregar);

    /// <summary>Agrupa las comandas pendientes como se reparten: día, sector, depósito.</summary>
    public static List<Dia> Armar(IEnumerable<ComandaPorEntregar> pendientes) =>
        pendientes
            .GroupBy(c => c.Fecha)
            .OrderBy(dia => dia.Key)
            .Select(dia => new Dia(dia.Key, dia
                .GroupBy(c => c.Sector)
                // En el orden en que se listan los sectores de la cocina
                .OrderBy(sector => Array.IndexOf(DbSeeder.Sectores, sector.Key)).ThenBy(sector => sector.Key)
                .Select(sector => new Sector(
                    sector.Key,
                    sector.Select(c => $"{c.Receta} ({c.Porciones})").ToList(),
                    PorDeposito(sector.SelectMany(c => c.Ingredientes))))
                .ToList()))
            .ToList();

    private static List<Deposito> PorDeposito(IEnumerable<IngredientePorEntregar> ingredientes) =>
        ingredientes
            .GroupBy(i => i.Deposito)
            // La cámara al final: lo refrigerado se saca último
            .OrderBy(deposito => deposito.Key == Models.Deposito.Camara)
            .Select(deposito => new Deposito(deposito.Key, deposito
                .GroupBy(i => (i.IdIngrediente, i.Unidad))
                .Select(filas =>
                {
                    var primero = filas.First();
                    var pide = filas.Sum(i => i.Cantidad);
                    // El envase se redondea sobre la suma: dos recetas del sector comparten el paquete
                    return new Renglon(primero.Ingrediente, primero.Unidad, pide,
                        Envases.Entregable(pide, primero.TamanoEnvase));
                })
                .OrderBy(r => r.Ingrediente)
                .ToList()))
            .ToList();

    public static byte[] Generar(List<Dia> dias, DateTime generado) => Documento(dias, generado).GeneratePdf();

    public static IDocument Documento(List<Dia> dias, DateTime generado) =>
        Document.Create(doc =>
        {
            foreach (var dia in dias)
            {
                doc.Page(pagina =>
                {
                    pagina.Size(PageSizes.A4);
                    pagina.Margin(36);
                    pagina.DefaultTextStyle(t => t.FontFamily(EstiloPdf.Tipografia).FontSize(11).FontColor(EstiloPdf.GrisTexto));

                    pagina.Header().Element(e => EstiloPdf.Encabezado(e,
                        "Entrega de bodega", $"Para el {dia.Fecha:dddd d/MM/yyyy}"));
                    pagina.Content().PaddingVertical(12).Element(e => Contenido(e, dia));
                    pagina.Footer().Element(e => EstiloPdf.PieDePagina(e, generado));
                });
            }
        });

    private static void Contenido(IContainer contenedor, Dia dia)
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(16);

            foreach (var sector in dia.Sectores)
            {
                columna.Item().Column(bloque =>
                {
                    bloque.Spacing(4);
                    bloque.Item().EnsureSpace(90).Column(titulo =>
                    {
                        titulo.Item().Text(sector.Nombre).FontSize(14).Bold().FontColor(EstiloPdf.AzulOscuro);
                        titulo.Item().Text(string.Join(" · ", sector.Recetas)).FontSize(10).FontColor(EstiloPdf.GrisSuave);
                    });

                    foreach (var deposito in sector.Depositos)
                        bloque.Item().Element(e => Tabla(e, deposito));
                });
            }
        });
    }

    private static void Tabla(IContainer contenedor, Deposito deposito)
    {
        contenedor.Table(tabla =>
        {
            tabla.ColumnsDefinition(c =>
            {
                c.RelativeColumn(5);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
            });

            tabla.Header(h =>
            {
                h.Cell().Element(EstiloPdf.CeldaEncabezado).Text(NombreDeposito.De(deposito.Cual));
                h.Cell().Element(EstiloPdf.CeldaEncabezado).AlignRight().Text("Pide");
                h.Cell().Element(EstiloPdf.CeldaEncabezado).AlignRight().Text("Entregar");
                h.Cell().Element(EstiloPdf.CeldaEncabezado).AlignRight().Text("Entregado");
            });

            foreach (var r in deposito.Renglones)
            {
                tabla.Cell().Element(EstiloPdf.Celda).Text(r.Ingrediente);
                tabla.Cell().Element(EstiloPdf.Celda).AlignRight().Text(FormatoCantidad.Formatear(r.Pide, r.Unidad));
                var entregar = tabla.Cell().Element(EstiloPdf.Celda).AlignRight()
                    .Text(FormatoCantidad.Formatear(r.Entregar, r.Unidad));
                // Resalta cuando sale un envase entero y no lo justo
                if (r.Entregar != r.Pide)
                    entregar.Bold();
                // Raya para anotar a mano
                tabla.Cell().Element(EstiloPdf.Celda).PaddingLeft(12).AlignBottom()
                    .LineHorizontal(0.75f).LineColor(EstiloPdf.GrisSuave);
            }
        });
    }
}
