using RecetarioMVC.Helpers;

namespace RecetarioMVC.Tests;

public class NombresDeSectorTests
{
    [Theory]
    [InlineData("Entrada", "Entradas")]
    [InlineData("Plato Principal", "Platos principales")]
    [InlineData("Guarnición", "Guarniciones")]
    [InlineData("Parrilla", "Parrilla")]
    [InlineData("plato principal", "Platos principales")]
    public void Plural_NombraCadaSector(string sector, string esperado) =>
        Assert.Equal(esperado, NombresDeSector.Plural(sector));

    [Fact]
    public void Plural_UnSectorDesconocidoQuedaComoEs() =>
        Assert.Equal("Bebida", NombresDeSector.Plural("Bebida"));

    [Fact]
    public void Orden_VaDeLaEntradaAlPostreYLosDesconocidosAlFinal()
    {
        Assert.True(NombresDeSector.Orden("Entrada") < NombresDeSector.Orden("Plato Principal"));
        Assert.True(NombresDeSector.Orden("Plato Principal") < NombresDeSector.Orden("Postre"));
        Assert.True(NombresDeSector.Orden("Salsa") < NombresDeSector.Orden("Bebida"));
    }

    [Theory]
    [InlineData("Opcional", "Guarnición")]
    [InlineData("Salsa", "Postre")]
    [InlineData("Decoración", "Bebida")]
    public void OrdenEnComanda_SigueElDeLaPantalla(string antes, string despues) =>
        Assert.True(NombresDeSector.OrdenEnComanda(antes) < NombresDeSector.OrdenEnComanda(despues));
}
