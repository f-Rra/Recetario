using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecetarioMVC.Controllers;
using RecetarioMVC.Data;

namespace RecetarioMVC.Tests;

// Los permisos son atributos, y un atributo que falta no rompe nada: la pantalla simplemente
// queda abierta. Estos tests recorren todos los controladores para que eso no pase sin que
// alguien lo note.
public class PermisosDeLosControladoresTests
{
    // Lo único que se puede abrir sin haber ingresado
    private static readonly string[] Anonimas =
    [
        "Acceso.Login", "Acceso.Denegado", "Home.Error", "Home.Estado"
    ];

    // Controladores enteros de cada perfil, y los que usan los dos
    private static readonly string[] SoloAdmin = ["Ingresos", "Productos", "Stock", "Usuarios"];
    private static readonly string[] SoloCocina = ["Comandas", "Ingredientes", "Menu", "Recetas", "Responsables", "Servicio"];
    private static readonly string[] AdminYCocina = ["Reportes"];

    private static IEnumerable<Type> Controladores() =>
        typeof(HomeController).Assembly.GetTypes()
            .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract);

    private static IEnumerable<MethodInfo> Acciones(Type controlador) =>
        controlador.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null);

    private static string Nombre(Type c) => c.Name.Replace("Controller", "");

    private static bool EsAnonima(Type c, MethodInfo m) =>
        m.GetCustomAttribute<AllowAnonymousAttribute>() is not null
        || c.GetCustomAttribute<AllowAnonymousAttribute>() is not null;

    // Los roles que pide la acción: los del método si los tiene, y si no los del controlador
    private static string? RolesQuePide(Type c, MethodInfo m) =>
        (m.GetCustomAttributes<AuthorizeAttribute>().FirstOrDefault()
         ?? c.GetCustomAttributes<AuthorizeAttribute>().FirstOrDefault())?.Roles;

    private static bool PideIngresar(Type c, MethodInfo m) =>
        m.GetCustomAttributes<AuthorizeAttribute>().Any() || c.GetCustomAttributes<AuthorizeAttribute>().Any();

    [Fact]
    public void TodaAccion_PideHaberIngresado_SalvoLasQueDebenSerAbiertas()
    {
        var abiertas = (from c in Controladores()
                        from m in Acciones(c)
                        where EsAnonima(c, m) || !PideIngresar(c, m)
                        select $"{Nombre(c)}.{m.Name}")
                       .Distinct()
                       .Order()
                       .ToList();

        Assert.Equal(Anonimas.Order(), abiertas);
    }

    [Fact]
    public void LosControladoresDeAdministracion_SonSoloParaElAdmin() => TodosPiden(SoloAdmin, DbSeeder.RolAdmin);

    [Fact]
    public void LosControladoresDeCocina_SonSoloParaCocina() => TodosPiden(SoloCocina, DbSeeder.RolCocina);

    [Fact]
    public void LosControladoresCompartidos_SonParaAdministracionYCocina() => TodosPiden(AdminYCocina, DbSeeder.AdminYCocina);

    private static void TodosPiden(string[] nombres, string esperado)
    {
        var controladores = Controladores().Where(c => nombres.Contains(Nombre(c))).ToList();
        Assert.Equal(nombres.Length, controladores.Count);

        foreach (var c in controladores)
        {
            foreach (var m in Acciones(c))
            {
                Assert.True(RolesQuePide(c, m) == esperado, $"{Nombre(c)}.{m.Name} no pide {esperado}.");
            }
        }
    }

    // Un [Authorize] a secas deja pasar a cualquiera que haya ingresado, y con el bodeguero eso
    // ya no alcanza: tiene que pedir roles. Las excepciones son salir de la
    // cuenta y el inicio, que cada uno deriva a su pantalla.
    [Fact]
    public void ElBodeguero_NoEntraAOtrasPantallas()
    {
        var abiertasAlBodeguero = (from c in Controladores()
                                   where Nombre(c) is not ("Acceso" or "Home" or "Bodega")
                                   from m in Acciones(c)
                                   where !EsAnonima(c, m)
                                   let roles = RolesQuePide(c, m)
                                   where roles is null || roles.Split(',').Contains(DbSeeder.RolBodeguero)
                                   select $"{Nombre(c)}.{m.Name}")
                                  .ToList();

        Assert.Empty(abiertasAlBodeguero);
    }

    // La pantalla del bodeguero es de él y del Admin
    [Fact]
    public void LaPantallaDeBodega_EsDelBodegueroYDelAdmin()
    {
        var bodega = Controladores().Single(c => Nombre(c) == "Bodega");

        Assert.All(Acciones(bodega), m => Assert.Equal(DbSeeder.AdminYBodeguero, RolesQuePide(bodega, m)));
    }

    [Fact]
    public void TodaAccionPost_ValidaElTokenAntifalsificacion()
    {
        var sinToken = (from c in Controladores()
                        from m in Acciones(c)
                        where m.GetCustomAttribute<HttpPostAttribute>() is not null
                        where m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() is null
                        select $"{Nombre(c)}.{m.Name}")
                       .ToList();

        Assert.Empty(sinToken);
    }
}
