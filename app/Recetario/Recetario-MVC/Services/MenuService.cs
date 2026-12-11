using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class MenuService : IMenuService
{
    private readonly ApplicationDbContext _context;
    private readonly IComandaService _comandas;
    private readonly TimeProvider _reloj;

    public MenuService(ApplicationDbContext context, IComandaService comandas, TimeProvider reloj)
    {
        _context = context;
        _comandas = comandas;
        _reloj = reloj;
    }

    public async Task<ArmadoDeComanda> ArmarComandaAsync(DateOnly fecha, int comensales)
    {
        if (comensales <= 0)
            return new(null, "Indicá la proyección de comensales.");

        if (fecha < _reloj.Hoy())
            return new(null, "La fecha de la comanda no puede ser anterior a hoy.");

        var recetas = await _context.MenuItems
            .Where(m => m.Fecha == fecha && m.Receta.Activo)
            .OrderBy(m => m.Fila).ThenBy(m => m.Receta.Nombre)
            .Select(m => m.IdReceta)
            .ToListAsync();

        if (recetas.Count == 0)
            return new(null, "Ese día no tiene menú cargado.");

        var carrito = new CarritoComanda { Comensales = comensales, Fecha = fecha };
        foreach (var idReceta in recetas)
        {
            var item = await _comandas.ObtenerParaCarritoAsync(idReceta);
            if (item is not null)
                carrito.Items.Add(item);
        }

        return new(carrito, null);
    }

    public async Task<MenuSemanaViewModel> ObtenerSemanaAsync(DateOnly dia)
    {
        var lunes = dia.Lunes();
        var viernes = lunes.AddDays(4);

        var platos = await _context.MenuItems
            .Where(m => m.Fecha >= lunes && m.Fecha <= viernes)
            .OrderBy(m => m.Fila).ThenBy(m => m.Receta.Nombre)
            .Select(m => new { m.Fecha, Plato = new MenuPlato
            {
                IdMenuItem = m.IdMenuItem, Fila = m.Fila, IdReceta = m.IdReceta, Receta = m.Receta.Nombre
            } })
            .ToListAsync();

        var recetas = await _context.Recetas
            .Where(r => r.Activo)
            .OrderBy(r => r.Clasificacion.Nombre).ThenBy(r => r.Nombre)
            .Select(r => new MenuRecetaOpcion { IdReceta = r.IdReceta, Nombre = r.Nombre, Sector = r.Clasificacion.Nombre })
            .ToListAsync();

        return new MenuSemanaViewModel
        {
            Lunes = lunes,
            Recetas = recetas,
            Dias = Enumerable.Range(0, 5).Select(i => lunes.AddDays(i))
                .Select(fecha => new MenuDia
                {
                    Fecha = fecha,
                    Platos = platos.Where(p => p.Fecha == fecha).Select(p => p.Plato).ToList()
                }).ToList()
        };
    }

    public async Task<string?> AgregarAsync(DateOnly fecha, FilaMenu fila, int idReceta)
    {
        if (fecha.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return "El menú es de lunes a viernes.";

        if (!Enum.IsDefined(fila))
            return "Elegí la fila del menú.";

        var receta = await _context.Recetas.FirstOrDefaultAsync(r => r.IdReceta == idReceta && r.Activo);
        if (receta is null)
            return "La receta no existe o está dada de baja.";

        if (await _context.MenuItems.AnyAsync(m => m.Fecha == fecha && m.IdReceta == idReceta))
            return $"{receta.Nombre} ya está en el menú de ese día.";

        _context.MenuItems.Add(new MenuItem { Fecha = fecha, Fila = fila, IdReceta = idReceta });
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task QuitarAsync(int idMenuItem)
    {
        var plato = await _context.MenuItems.FindAsync(idMenuItem);
        if (plato is null)
            return;

        _context.MenuItems.Remove(plato);
        await _context.SaveChangesAsync();
    }

    public async Task<string?> CopiarSemanaAsync(DateOnly semanaOrigen, DateOnly semanaDestino)
    {
        var origen = semanaOrigen.Lunes();
        var destino = semanaDestino.Lunes();

        if (origen == destino)
            return "Elegí otra semana para copiar.";

        if (await _context.MenuItems.AnyAsync(m => m.Fecha >= destino && m.Fecha <= destino.AddDays(4)))
            return "Esa semana ya tiene platos cargados. Quitalos antes de copiar.";

        var platos = await _context.MenuItems
            .Where(m => m.Fecha >= origen && m.Fecha <= origen.AddDays(4) && m.Receta.Activo)
            .ToListAsync();

        if (platos.Count == 0)
            return "La semana que se quiere copiar no tiene menú.";

        var dias = destino.DayNumber - origen.DayNumber;
        _context.MenuItems.AddRange(platos.Select(p => new MenuItem
        {
            Fecha = p.Fecha.AddDays(dias),
            Fila = p.Fila,
            IdReceta = p.IdReceta
        }));
        await _context.SaveChangesAsync();
        return null;
    }
}
