using RecetarioMVC.Helpers;

namespace RecetarioMVC.Tests;

// La semana de Ingresos arranca el lunes y no se rompe con fechas raras de la dirección
public class SemanaDeIngresosTests
{
    private static readonly DateOnly Miercoles = new(2026, 12, 23);

    [Theory]
    [InlineData(2026, 12, 21)] // lunes
    [InlineData(2026, 12, 23)] // miércoles
    [InlineData(2026, 12, 27)] // domingo: es de la semana que arrancó el lunes 21
    public void ElLunes_EsElDeLaSemanaDeEsaFecha(int anio, int mes, int dia)
    {
        Assert.Equal(new DateOnly(2026, 12, 21), SemanaDeIngresos.LunesDe(new DateOnly(anio, mes, dia), Miercoles));
    }

    [Fact]
    public void SinFecha_EsLaSemanaDeHoy()
    {
        Assert.Equal(new DateOnly(2026, 12, 21), SemanaDeIngresos.LunesDe(null, Miercoles));
    }

    [Fact]
    public void UnaFechaFueraDeRango_CaeEnLaSemanaDeHoy()
    {
        Assert.Equal(new DateOnly(2026, 12, 21), SemanaDeIngresos.LunesDe(DateOnly.MaxValue, Miercoles));
        Assert.Equal(new DateOnly(2026, 12, 21), SemanaDeIngresos.LunesDe(DateOnly.MinValue, Miercoles));
    }

    [Fact]
    public void ElRango_AclaraElMesSoloCuandoCambia()
    {
        Assert.Equal("21 al 26 de diciembre", SemanaDeIngresos.Rango(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 26)));
        Assert.Equal("28 de diciembre al 2 de enero", SemanaDeIngresos.Rango(new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 2)));
    }

    [Fact]
    public void LosNombresDeLosDias_VanEnEspanol()
    {
        Assert.Equal("MIÉ", SemanaDeIngresos.DiaCorto(Miercoles));
        Assert.Equal("Miércoles 23 de diciembre", SemanaDeIngresos.DiaLargo(Miercoles));
    }
}
