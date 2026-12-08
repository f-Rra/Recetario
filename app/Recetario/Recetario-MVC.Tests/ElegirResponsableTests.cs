using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Controllers;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Tests;

// Cambiar quién hace una receta desde la comandera. El id de la persona viene del navegador, así
// que la acción tiene que ignorar uno que no existe.
public class ElegirResponsableTests
{
    private sealed class SesionEnMemoria : ISession
    {
        private readonly Dictionary<string, byte[]> _datos = new();

        public bool IsAvailable => true;
        public string Id => "prueba";
        public IEnumerable<string> Keys => _datos.Keys;
        public void Clear() => _datos.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _datos.Remove(key);
        public void Set(string key, byte[] value) => _datos[key] = value;
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out byte[]? value) => _datos.TryGetValue(key, out value);
    }

    private static (ComandasController Controlador, ISession Sesion, ApplicationDbContext Contexto) Armar()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var contexto = new ApplicationDbContext(opciones);
        contexto.Personas.AddRange(
            new Persona { IdPersona = 1, Nombre = "María", Apellido = "López" },
            new Persona { IdPersona = 2, Nombre = "Ana", Apellido = "Ruiz" });
        contexto.SaveChanges();

        var reloj = RelojDePrueba.Cualquiera();
        var sesion = new SesionEnMemoria();
        CarritoSesion.Guardar(sesion, new CarritoComanda
        {
            Comensales = 10,
            Items = [new CarritoItem { IdReceta = 7, Nombre = "Milanesas", IdClasificacion = 1 }]
        });

        var controlador = new ComandasController(new ComandaService(contexto, reloj), null!, reloj, null!)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { Session = sesion } }
        };
        return (controlador, sesion, contexto);
    }

    [Fact]
    public async Task ElegirUnaPersona_QuedaGuardadaEnElCarrito()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;

        await controlador.ElegirResponsable(idReceta: 7, idPersona: 2);

        Assert.Equal(2, CarritoSesion.Obtener(sesion).Items.Single().IdPersonaElegida);
    }

    [Fact]
    public async Task ElegirUnaPersonaQueNoExiste_NoSeGuarda()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;

        await controlador.ElegirResponsable(idReceta: 7, idPersona: 999);

        Assert.Null(CarritoSesion.Obtener(sesion).Items.Single().IdPersonaElegida);
    }

    [Fact]
    public async Task SinPersona_VuelveAlResponsableDelSector()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;
        await controlador.ElegirResponsable(idReceta: 7, idPersona: 2);

        await controlador.ElegirResponsable(idReceta: 7, idPersona: null);

        Assert.Null(CarritoSesion.Obtener(sesion).Items.Single().IdPersonaElegida);
    }

    [Fact]
    public void ElegirComensales_QuedaGuardadoEnLaReceta_YNoCambiaLosQueIngresaron()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;

        controlador.ElegirComensales(idReceta: 7, comensales: 4);

        var carrito = CarritoSesion.Obtener(sesion);
        Assert.Equal(4, carrito.Items.Single().Comensales);
        Assert.Equal(10, carrito.Comensales);
        Assert.Equal(4, carrito.ComensalesDe(carrito.Items.Single()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public void ElegirComensales_VacioOInvalido_VuelveALosQueIngresaron(int? comensales)
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;
        controlador.ElegirComensales(idReceta: 7, comensales: 4);

        controlador.ElegirComensales(idReceta: 7, comensales: comensales);

        var carrito = CarritoSesion.Obtener(sesion);
        Assert.Null(carrito.Items.Single().Comensales);
        Assert.Equal(10, carrito.ComensalesDe(carrito.Items.Single()));
    }

    [Fact]
    public void ElegirComensalesDeUnaRecetaQueNoEstaEnElCarrito_NoCambiaNada()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;

        controlador.ElegirComensales(idReceta: 99, comensales: 4);

        Assert.Null(CarritoSesion.Obtener(sesion).Items.Single().Comensales);
    }

    [Fact]
    public async Task ElegirParaUnaRecetaQueNoEstaEnElCarrito_NoCambiaNada()
    {
        var (controlador, sesion, contexto) = Armar();
        using var _ = contexto;

        var resultado = await controlador.ElegirResponsable(idReceta: 99, idPersona: 2);

        Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Null(CarritoSesion.Obtener(sesion).Items.Single().IdPersonaElegida);
    }
}
