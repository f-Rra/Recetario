using RecetarioMVC.Helpers;
using RecetarioMVC.Models;

namespace RecetarioMVC.Tests;

public class NombreProveedorTests
{
    [Theory]
    [InlineData(Proveedor.Verduleria, "Cámara · lunes y miércoles")]
    [InlineData(Proveedor.Secos, "Bodega · martes y jueves")]
    [InlineData(Proveedor.Carnes, "Cámara · sin día fijo")]
    [InlineData(Proveedor.Congelados, "Bodega · sin día fijo")]
    public void Detalle_DiceDondeSeGuardaYCuandoLlega(Proveedor proveedor, string esperado) =>
        Assert.Equal(esperado, NombreProveedor.Detalle(proveedor));
}
