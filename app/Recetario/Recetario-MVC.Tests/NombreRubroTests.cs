using RecetarioMVC.Helpers;
using RecetarioMVC.Models;

namespace RecetarioMVC.Tests;

public class NombreRubroTests
{
    [Theory]
    [InlineData(Rubro.Verduleria, "Cámara · lunes y miércoles")]
    [InlineData(Rubro.Secos, "Bodega · martes y jueves")]
    [InlineData(Rubro.Carnes, "Cámara · sin día fijo")]
    [InlineData(Rubro.Congelados, "Bodega · sin día fijo")]
    public void Detalle_DiceDondeSeGuardaYCuandoLlega(Rubro rubro, string esperado) =>
        Assert.Equal(esperado, NombreRubro.Detalle(rubro));
}
