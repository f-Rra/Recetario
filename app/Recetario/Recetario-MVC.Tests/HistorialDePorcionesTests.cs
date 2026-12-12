using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Las porciones salen de lo que se cocinó la última vez en un día parecido
public class HistorialDePorcionesTests
{
    private static readonly DateOnly Lunes = new(2026, 3, 9);

    private static ApplicationDbContext CrearContexto(params (int Dias, int Porciones, int? Sobraron)[] cocinadas)
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        foreach (var (dias, porciones, sobraron) in cocinadas)
            context.Comandas.Add(new Comanda
            {
                IdReceta = 1, Fecha = Lunes.AddDays(dias), Porciones = porciones, PorcionesSobrantes = sobraron,
                UsuarioId = "u1", IdPersona = 1
            });
        context.SaveChanges();
        return context;
    }

    private static async Task<UltimaVez?> UltimaAsync(ApplicationDbContext context, DateOnly fecha) =>
        (await context.UltimasPorcionesAsync([1], fecha)).GetValueOrDefault(1);

    [Theory]
    [InlineData("2026-03-09", "2026-03-11", true)]    // lunes y miércoles
    [InlineData("2026-03-10", "2026-03-12", true)]    // martes y jueves
    [InlineData("2026-03-13", "2026-03-20", true)]    // viernes con viernes
    [InlineData("2026-03-09", "2026-03-10", false)]
    [InlineData("2026-03-12", "2026-03-13", false)]   // el viernes va aparte
    public void LosDiasSeParecenPorLaGenteQueViene(string uno, string otro, bool parecidos)
    {
        Assert.Equal(parecidos, HistorialDePorciones.MismoTipoDeDia(DateOnly.Parse(uno), DateOnly.Parse(otro)));
    }

    [Fact]
    public async Task PrefiereElUltimoDiaParecido_AunqueHayaUnoMasNuevoDeOtroTipo()
    {
        using var context = CrearContexto((-7, 600, 20), (-6, 450, 5));   // lunes y martes pasados

        var ultima = await UltimaAsync(context, Lunes);

        Assert.Equal(new UltimaVez(Lunes.AddDays(-7), 600, 20, true), ultima);
    }

    [Fact]
    public async Task SinNingunDiaParecido_MuestraLaUltima_PeroNoLaUsa()
    {
        using var context = CrearContexto((-6, 450, null));   // solo un martes

        var ultima = await UltimaAsync(context, Lunes);

        Assert.Equal(new UltimaVez(Lunes.AddDays(-6), 450, null, false), ultima);
        Assert.Null(new CarritoItem { UltimaVez = ultima }.PorcionesDe);
    }

    [Fact]
    public async Task DosComandasDelMismoDia_SeSuman()
    {
        using var context = CrearContexto((-7, 100, 4), (-7, 50, null));

        Assert.Equal(new UltimaVez(Lunes.AddDays(-7), 150, 4, true), await UltimaAsync(context, Lunes));
    }

    [Fact]
    public async Task NoMiraElMismoDiaNiLoMuyViejo()
    {
        using var context = CrearContexto((0, 600, null), (7, 600, null), (-98, 600, null));

        Assert.Null(await UltimaAsync(context, Lunes));
    }

    [Fact]
    public void LoEscritoAMano_GanaSobreLaUltimaVez()
    {
        var item = new CarritoItem { Porciones = 80, UltimaVez = new UltimaVez(Lunes, 600, null, true) };

        Assert.Equal(80, item.PorcionesDe);
    }
}
