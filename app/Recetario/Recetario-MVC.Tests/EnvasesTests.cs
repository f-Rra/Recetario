using RecetarioMVC.Helpers;

namespace RecetarioMVC.Tests;

// Un envase cerrado se entrega entero: lo pedido sube al envase completo más cercano
public class EnvasesTests
{
    [Theory]
    [InlineData(1.5, 5, 5)]       // pan rallado: se piden 1,5 kg y sale el envase de 5
    [InlineData(5, 5, 5)]         // justo un envase
    [InlineData(5.5, 5, 10)]      // un poco más de uno: dos
    [InlineData(12, 5, 15)]
    [InlineData(0.25, 1, 1)]
    public void ConEnvase_SubeAlEnvaseEntero(decimal pedido, decimal envase, decimal esperado)
    {
        Assert.Equal(esperado, Envases.Entregable(pedido, envase));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    public void SinEnvaseValido_QuedaLoPedido(double? envase)
    {
        decimal? tamano = envase is null ? null : (decimal)envase;

        Assert.Equal(1.5m, Envases.Entregable(1.5m, tamano));
    }

    [Fact]
    public void UnaCantidadEnCero_NoSeConvierteEnUnEnvase()
    {
        Assert.Equal(0m, Envases.Entregable(0m, 5m));
    }
}
