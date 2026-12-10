using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.Services;

namespace RecetarioMVC.Tests;

// Lo que quedó abierto en la cocina: se ve hasta que alguien marca que se usó o se tiró
public class SobranteServiceTests
{
    private static ApplicationDbContext CrearContexto()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        var kg = new Unidad { IdUnidad = 1, Nombre = "Kilogramo", Abreviatura = "kg" };
        context.AddRange(
            kg,
            new Ingrediente { IdIngrediente = 1, Codigo = "ING001", Descripcion = "Pan rallado", IdUnidad = 1, Unidad = kg, StockActual = 4m },
            new ApplicationUser { Id = "u1", Nombre = "Bodega", Apellido = "Test" },
            Sobrante(1, LugarSobrante.EstanteriaCocina, new DateTime(2026, 12, 8)),
            Sobrante(2, LugarSobrante.Pasteleria, new DateTime(2026, 12, 9)));
        context.SaveChanges();
        return context;
    }

    private static Sobrante Sobrante(int id, LugarSobrante lugar, DateTime fecha) => new()
    {
        IdSobrante = id, IdIngrediente = 1, IdUnidad = 1, Cantidad = 3m, Lugar = lugar,
        IdComanda = 1, UsuarioId = "u1", Fecha = fecha
    };

    private static SobranteService Servicio(ApplicationDbContext context) => new(context, RelojDePrueba.Cualquiera());

    [Fact]
    public async Task Listar_VanPorLugar()
    {
        using var context = CrearContexto();

        var lista = await Servicio(context).ListarAsync();

        Assert.Equal([2, 1], lista.Select(s => s.IdSobrante));
    }

    [Theory]
    [InlineData(CierreSobrante.Usado)]
    [InlineData(CierreSobrante.Descartado)]
    public async Task Cerrar_LoSacaDeLaCocina_SinTocarElStock(CierreSobrante cierre)
    {
        using var context = CrearContexto();

        Assert.Null(await Servicio(context).CerrarAsync(1, cierre, "u1"));

        var sobrante = (await context.Sobrantes.FindAsync(1))!;
        Assert.Equal(cierre, sobrante.Cierre);
        Assert.NotNull(sobrante.FechaCierre);
        Assert.Equal("u1", sobrante.CerradoPorId);
        Assert.Equal(2, Assert.Single(await Servicio(context).ListarAsync()).IdSobrante);
        Assert.Equal(4m, (await context.Ingredientes.FindAsync(1))!.StockActual);
    }

    [Fact]
    public async Task Cerrar_DosVeces_NoCambiaComoSeCerro()
    {
        using var context = CrearContexto();
        await Servicio(context).CerrarAsync(1, CierreSobrante.Usado, "u1");

        Assert.NotNull(await Servicio(context).CerrarAsync(1, CierreSobrante.Descartado, "u1"));
        Assert.Equal(CierreSobrante.Usado, (await context.Sobrantes.FindAsync(1))!.Cierre);
    }

    [Theory]
    [InlineData(99, CierreSobrante.Usado)]   // no existe
    [InlineData(1, (CierreSobrante)0)]       // sin motivo
    public async Task Cerrar_MalPedido_Falla(int id, CierreSobrante cierre)
    {
        using var context = CrearContexto();

        Assert.NotNull(await Servicio(context).CerrarAsync(id, cierre, "u1"));
        Assert.Equal(2, (await Servicio(context).ListarAsync()).Count);
    }
}
