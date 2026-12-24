using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ServicioService : IServicioService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public ServicioService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<ServicioDiaViewModel> ObtenerDiaAsync(DateOnly fecha)
    {
        var comandas = await _context.Comandas
            .Where(c => c.Fecha == fecha && !c.Borrador)
            .OrderBy(c => c.Receta.Clasificacion.Nombre).ThenBy(c => c.Receta.Nombre).ThenBy(c => c.IdComanda)
            .Select(c => new ServicioComandaItem
            {
                IdComanda = c.IdComanda,
                Receta = c.Receta.Nombre,
                Sector = c.Receta.Clasificacion.Nombre,
                Porciones = c.Porciones,
                Sobrantes = c.PorcionesSobrantes
            })
            .ToListAsync();

        return new ServicioDiaViewModel { Fecha = fecha, Comandas = comandas };
    }

    public async Task<string?> AnotarAsync(DateOnly fecha, IReadOnlyDictionary<int, int?> sobrantes)
    {
        if (fecha > _reloj.Hoy())
            return "Ese servicio todavía no pasó.";

        var ids = sobrantes.Keys.ToList();
        var comandas = await _context.Comandas
            .Where(c => c.Fecha == fecha && ids.Contains(c.IdComanda))
            .Include(c => c.Receta)
            .ToListAsync();

        foreach (var comanda in comandas)
        {
            var cantidad = sobrantes[comanda.IdComanda];
            if (cantidad is < 0)
                return $"{comanda.Receta.Nombre}: lo que sobró no puede ser negativo.";
            if (cantidad > comanda.Porciones)
                return $"{comanda.Receta.Nombre}: no pueden sobrar más de las {comanda.Porciones} porciones que se cocinaron.";
        }

        foreach (var comanda in comandas)
            comanda.PorcionesSobrantes = sobrantes[comanda.IdComanda];

        await _context.SaveChangesAsync();
        return null;
    }
}
