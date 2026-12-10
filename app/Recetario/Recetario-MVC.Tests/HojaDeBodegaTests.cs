using RecetarioMVC.Models;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// La hoja impresa: las comandas pendientes sumadas como las reparte la bodega
public class HojaDeBodegaTests
{
    static HojaDeBodegaTests() =>
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private static readonly DateOnly Viernes = new(2026, 12, 11);

    private static IngredientePorEntregar Ing(
        int id, string nombre, decimal cantidad, Deposito deposito = Deposito.Bodega, decimal? envase = null) =>
        new() { IdIngrediente = id, Ingrediente = nombre, Cantidad = cantidad, Unidad = "kg", Deposito = deposito, TamanoEnvase = envase };

    private static ComandaPorEntregar Comanda(
        string receta, string sector, DateOnly fecha, params IngredientePorEntregar[] ingredientes) =>
        new() { Receta = receta, Sector = sector, Porciones = 40, Fecha = fecha, Ingredientes = ingredientes.ToList() };

    private static List<ComandaPorEntregar> Pendientes() =>
    [
        Comanda("Milanesas", "Plato Principal", Viernes,
            Ing(1, "Pan rallado", 1.5m, envase: 5m), Ing(2, "Huevo", 2m, Deposito.Camara)),
        Comanda("Pollo al horno", "Plato Principal", Viernes, Ing(1, "Pan rallado", 1m, envase: 5m)),
        Comanda("Sopa crema", "Entrada", Viernes, Ing(3, "Zapallo", 6m, Deposito.Camara)),
        Comanda("Flan", "Postre", Viernes.AddDays(3), Ing(2, "Huevo", 4m, Deposito.Camara))
    ];

    [Fact]
    public void Armar_SeparaPorDia_YPorSectorEnElOrdenDeLaCocina()
    {
        var dias = BodegaPdf.Armar(Pendientes());

        Assert.Equal([Viernes, Viernes.AddDays(3)], dias.Select(d => d.Fecha));
        Assert.Equal(["Entrada", "Plato Principal"], dias[0].Sectores.Select(s => s.Nombre));
        Assert.Equal(["Milanesas (40)", "Pollo al horno (40)"], dias[0].Sectores[1].Recetas);
    }

    [Fact]
    public void Armar_SumaDentroDelSector_YRedondeaElEnvaseSobreLaSuma()
    {
        var principal = BodegaPdf.Armar(Pendientes())[0].Sectores[1];

        Assert.Equal([Deposito.Bodega, Deposito.Camara], principal.Depositos.Select(d => d.Cual));
        var pan = Assert.Single(principal.Depositos[0].Renglones);
        Assert.Equal(2.5m, pan.Pide);
        Assert.Equal(5m, pan.Entregar);   // un paquete, no uno por receta
        var huevo = Assert.Single(principal.Depositos[1].Renglones);
        Assert.Equal((2m, 2m), (huevo.Pide, huevo.Entregar));
    }

    [Fact]
    public void LaHoja_SeDibuja()
    {
        var pdf = BodegaPdf.Generar(BodegaPdf.Armar(Pendientes()), new DateTime(2026, 12, 10, 17, 0, 0));

        Assert.Equal("%PDF-"u8.ToArray(), pdf[..5]);
    }
}
