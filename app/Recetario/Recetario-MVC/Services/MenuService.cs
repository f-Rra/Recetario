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

    public async Task<ArmadoDeComanda> ArmarComandaAsync(DateOnly fecha)
    {
        if (fecha < _reloj.Hoy())
            return new(null, "La fecha de la comanda no puede ser anterior a hoy.");

        var recetas = await _context.MenuItems
            .Where(m => m.Fecha == fecha && m.Receta.Activo)
            .OrderBy(m => m.Fila).ThenBy(m => m.Receta.Nombre)
            .Select(m => m.IdReceta)
            .ToListAsync();

        if (recetas.Count == 0)
            return new(null, "Ese día no tiene menú cargado.");

        // Las fijas salen todos los días sin estar cargadas en el menú: van en la misma comanda
        var fijas = await _context.Recetas
            .Where(r => r.Activo && r.Fija && SectoresDelMenu.ConFijas.Contains(r.Clasificacion.Nombre))
            .OrderBy(r => r.Clasificacion.Nombre).ThenBy(r => r.Nombre)
            .Select(r => r.IdReceta)
            .ToListAsync();
        recetas.AddRange(fijas.Except(recetas).ToList());

        var carrito = new CarritoComanda { Fecha = fecha };
        foreach (var idReceta in recetas)
        {
            var item = await _comandas.ObtenerParaCarritoAsync(idReceta);
            if (item is not null)
                carrito.Items.Add(item);
        }

        await _comandas.CompletarPorcionesAsync(carrito, fecha);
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

        var cambios = await _context.MenuCambios
            .Where(c => c.Fecha >= lunes && c.Fecha <= viernes)
            .OrderBy(c => c.Registrado)
            .Select(c => new { c.Fecha, c.IdRecetaNueva, Anterior = c.RecetaAnterior.Nombre })
            .ToListAsync();

        foreach (var p in platos)
            p.Plato.Anterior = cambios
                .LastOrDefault(c => c.Fecha == p.Fecha && c.IdRecetaNueva == p.Plato.IdReceta)?.Anterior;

        var activas = await _context.Recetas
            .Where(r => r.Activo)
            .OrderBy(r => r.Clasificacion.Nombre).ThenBy(r => r.Nombre)
            .Select(r => new { r.IdReceta, r.Nombre, Sector = r.Clasificacion.Nombre, r.Fija })
            .ToListAsync();

        var recetas = activas
            .Select(r => new MenuRecetaOpcion { IdReceta = r.IdReceta, Nombre = r.Nombre, Sector = r.Sector })
            .ToList();
        var idsFijas = activas.Where(r => r.Fija).Select(r => r.IdReceta).ToHashSet();

        return new MenuSemanaViewModel
        {
            Lunes = lunes,
            Recetas = recetas,
            EnsaladasFijas = recetas
                .Where(r => idsFijas.Contains(r.IdReceta) && SectoresDelMenu.Ensaladas.Contains(r.Sector)).ToList(),
            PostresFijos = recetas
                .Where(r => idsFijas.Contains(r.IdReceta) && SectoresDelMenu.Postres.Contains(r.Sector)).ToList(),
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

    public async Task<MenuReemplazoViewModel?> ObtenerParaReemplazarAsync(int idMenuItem)
    {
        var plato = await _context.MenuItems
            .Where(m => m.IdMenuItem == idMenuItem)
            .Select(m => new MenuReemplazoViewModel
            {
                IdMenuItem = m.IdMenuItem, Fecha = m.Fecha, Fila = m.Fila, Actual = m.Receta.Nombre
            })
            .FirstOrDefaultAsync();

        if (plato is null)
            return null;

        // Las que ya están ese día no pueden ocupar el lugar: una receta va una sola vez por día
        var yaEstan = _context.MenuItems.Where(m => m.Fecha == plato.Fecha).Select(m => m.IdReceta);
        plato.Recetas = await _context.Recetas
            .Where(r => r.Activo && !yaEstan.Contains(r.IdReceta))
            .OrderBy(r => r.Clasificacion.Nombre).ThenBy(r => r.Nombre)
            .Select(r => new MenuRecetaOpcion { IdReceta = r.IdReceta, Nombre = r.Nombre, Sector = r.Clasificacion.Nombre })
            .ToListAsync();
        return plato;
    }

    public async Task<string?> ReemplazarAsync(int idMenuItem, int idRecetaNueva, string? motivo, string usuarioId)
    {
        var plato = await _context.MenuItems.Include(m => m.Receta).FirstOrDefaultAsync(m => m.IdMenuItem == idMenuItem);
        if (plato is null)
            return "Ese plato ya no está en el menú.";

        if (plato.Fecha < _reloj.Hoy())
            return "Ese día ya pasó: no se puede cambiar el menú.";

        if (plato.IdReceta == idRecetaNueva)
            return "Elegí una receta distinta a la que está.";

        var nueva = await _context.Recetas.FirstOrDefaultAsync(r => r.IdReceta == idRecetaNueva && r.Activo);
        if (nueva is null)
            return "La receta no existe o está dada de baja.";

        if (await _context.MenuItems.AnyAsync(m => m.Fecha == plato.Fecha && m.IdReceta == idRecetaNueva))
            return $"{nueva.Nombre} ya está en el menú de ese día.";

        motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        if (motivo?.Length > 200)
            return "El motivo puede tener hasta 200 caracteres.";

        _context.MenuCambios.Add(new MenuCambio
        {
            Fecha = plato.Fecha,
            Fila = plato.Fila,
            IdRecetaAnterior = plato.IdReceta,
            IdRecetaNueva = idRecetaNueva,
            Motivo = motivo,
            Registrado = _reloj.Ahora(),
            UsuarioId = usuarioId
        });
        plato.IdReceta = idRecetaNueva;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<MenuCambiosViewModel> ObtenerCambiosAsync(DateOnly dia)
    {
        var lunes = dia.Lunes();
        var cambios = await _context.MenuCambios
            .Where(c => c.Fecha >= lunes && c.Fecha <= lunes.AddDays(4))
            .OrderBy(c => c.Fecha).ThenBy(c => c.Fila).ThenBy(c => c.Registrado)
            .Select(c => new MenuCambioItem
            {
                Fecha = c.Fecha, Fila = c.Fila, Anterior = c.RecetaAnterior.Nombre, Nueva = c.RecetaNueva == null ? null : c.RecetaNueva.Nombre,
                Motivo = c.Motivo, Registrado = c.Registrado, Usuario = c.Usuario.UserName!
            })
            .ToListAsync();

        return new MenuCambiosViewModel { Lunes = lunes, Cambios = cambios };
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
