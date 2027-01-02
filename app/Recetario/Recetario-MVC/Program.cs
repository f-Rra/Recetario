using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF con licencia Community
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// Cultura es-AR en toda la app: decimales con coma en binding y formato
var culturaArgentina = new CultureInfo("es-AR");
CultureInfo.DefaultThreadCurrentCulture = culturaArgentina;
CultureInfo.DefaultThreadCurrentUICulture = culturaArgentina;

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RecetarioMVC")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Sin registro público: los usuarios los crea el Admin
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<RecetarioMVC.Helpers.IdentityErrorDescriberEspanol>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Acceso/Login";
    options.AccessDeniedPath = "/Acceso/Denegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});

// La sesión dura 8 horas, pero en cada pedido se revisa que el sello de seguridad del
// usuario siga siendo el mismo (por defecto Identity lo revisa cada 30 minutos). El sello
// cambia cuando se desactiva al usuario o se le restablece la contraseña: así quien ya
// estaba adentro queda afuera en el pedido siguiente, no horas después.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

builder.Services.AddScoped<RecetarioMVC.Services.IMenuDelDiaService, RecetarioMVC.Services.MenuDelDiaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IIngredienteService, RecetarioMVC.Services.IngredienteService>();
builder.Services.AddScoped<RecetarioMVC.Services.IProductoService, RecetarioMVC.Services.ProductoService>();
builder.Services.AddScoped<RecetarioMVC.Services.IRecetaService, RecetarioMVC.Services.RecetaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IComandaService, RecetarioMVC.Services.ComandaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IComandaDiaService, RecetarioMVC.Services.ComandaDiaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IPersonaService, RecetarioMVC.Services.PersonaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IEntregaService, RecetarioMVC.Services.EntregaService>();
builder.Services.AddScoped<RecetarioMVC.Services.IStockService, RecetarioMVC.Services.StockService>();
builder.Services.AddScoped<RecetarioMVC.Services.IIngresoService, RecetarioMVC.Services.IngresoService>();
builder.Services.AddScoped<RecetarioMVC.Services.IMenuService, RecetarioMVC.Services.MenuService>();
builder.Services.AddScoped<RecetarioMVC.Services.IFaltantesService, RecetarioMVC.Services.FaltantesService>();
builder.Services.AddScoped<RecetarioMVC.Services.IServicioService, RecetarioMVC.Services.ServicioService>();
builder.Services.AddScoped<RecetarioMVC.Services.IReporteService, RecetarioMVC.Services.ReporteService>();
builder.Services.AddScoped<RecetarioMVC.Services.Catalogo.ImportadorCatalogo>();

// El reloj de la aplicación: siempre da la hora de Argentina, esté donde esté el servidor
builder.Services.AddSingleton<TimeProvider, RecetarioMVC.Helpers.RelojArgentina>();

// El pedido en curso de la comandera vive en la sesión
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// "1.5" en un formulario es un error y no un 15: ver DecimalEsArModelBinder
builder.Services.AddControllersWithViews(opciones =>
    opciones.ModelBinderProviders.Insert(0, new RecetarioMVC.Helpers.DecimalEsArModelBinderProvider()));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Las respuestas de error sin contenido (404, 400…) se muestran con la página de la app
// en vez de una hoja en blanco. Conserva el código de estado original.
app.UseStatusCodePagesWithReExecute("/Home/Estado/{0}");

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culturaArgentina),
    SupportedCultures = [culturaArgentina],
    SupportedUICultures = [culturaArgentina]
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);

    // "dotnet run -- importar-catalogo archivo.xlsx" carga el catálogo y termina, sin levantar la web
    if (args is ["importar-catalogo", var archivo])
    {
        var importador = scope.ServiceProvider.GetRequiredService<RecetarioMVC.Services.Catalogo.ImportadorCatalogo>();
        var resumen = await importador.ImportarAsync(RecetarioMVC.Services.Catalogo.LectorCatalogo.Leer(archivo));

        foreach (var aviso in resumen.Avisos)
            Console.WriteLine($"Aviso: {aviso}");
        Console.WriteLine($"Rubros nuevos: {resumen.RubrosNuevos}. Subrubros nuevos: {resumen.SubrubrosNuevos}. " +
                          $"Ingredientes nuevos: {resumen.IngredientesNuevos}. " +
                          $"Artículos nuevos: {resumen.ArticulosNuevos}, actualizados: {resumen.ArticulosActualizados}.");
        return;
    }
}

app.Run();
