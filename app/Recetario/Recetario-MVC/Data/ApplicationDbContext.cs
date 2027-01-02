using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clasificacion> Clasificaciones => Set<Clasificacion>();
    public DbSet<Unidad> Unidades => Set<Unidad>();
    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Rubro> Rubros => Set<Rubro>();
    public DbSet<Subrubro> Subrubros => Set<Subrubro>();
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<IngredienteReceta> IngredientesReceta => Set<IngredienteReceta>();
    public DbSet<Procedimiento> Procedimientos => Set<Procedimiento>();
    public DbSet<Comanda> Comandas => Set<Comanda>();
    public DbSet<Modificacion> Modificaciones => Set<Modificacion>();
    public DbSet<IngredienteComanda> IngredientesComanda => Set<IngredienteComanda>();
    public DbSet<PasoComanda> PasosComanda => Set<PasoComanda>();
    public DbSet<MovimientoStock> MovimientosStock => Set<MovimientoStock>();
    public DbSet<InventarioRealizado> Inventarios => Set<InventarioRealizado>();
    public DbSet<InventarioDetalle> InventariosDetalle => Set<InventarioDetalle>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<MenuCambio> MenuCambios => Set<MenuCambio>();
    public DbSet<Sobrante> Sobrantes => Set<Sobrante>();
    public DbSet<Ingreso> Ingresos => Set<Ingreso>();
    public DbSet<IngresoDetalle> IngresosDetalle => Set<IngresoDetalle>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
