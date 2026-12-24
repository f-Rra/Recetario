using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ServicioService : IServicioService
{
    private const int DiasDeHistorial = 180;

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
            .Select(c => new ServicioComandaItem
            {
                IdComanda = c.IdComanda,
                IdReceta = c.IdReceta,
                Receta = c.Receta.Nombre,
                Sector = c.Receta.Clasificacion.Nombre,
                Porciones = c.Porciones,
                Sobrantes = c.PorcionesSobrantes
            })
            .ToListAsync();

        var historial = await HistorialAsync(comandas.Select(c => c.IdReceta).Distinct().ToList(), fecha);
        foreach (var comanda in comandas)
            comanda.Historial = historial.GetValueOrDefault(comanda.IdReceta) ?? new();

        return new ServicioDiaViewModel
        {
            Fecha = fecha,
            Semana = await SemanaAsync(fecha.Lunes()),
            // En el mismo orden de sectores que las comandas
            Comandas = comandas
                .OrderBy(c => NombresDeSector.Orden(c.Sector)).ThenBy(c => c.Receta).ThenBy(c => c.IdComanda)
                .ToList()
        };
    }

    private async Task<List<DiaDeServicio>> SemanaAsync(DateOnly lunes)
    {
        var viernes = lunes.AddDays(4);
        var filas = await _context.Comandas
            .Where(c => c.Fecha >= lunes && c.Fecha <= viernes && !c.Borrador)
            .Select(c => new { c.Fecha, c.PorcionesSobrantes })
            .ToListAsync();

        return Enumerable.Range(0, 5).Select(i => lunes.AddDays(i))
            .Select(dia => new DiaDeServicio(dia,
                filas.Count(f => f.Fecha == dia && f.PorcionesSobrantes is not null),
                filas.Count(f => f.Fecha == dia)))
            .ToList();
    }

    private async Task<Dictionary<int, List<ServicioAnterior>>> HistorialAsync(List<int> recetas, DateOnly fecha)
    {
        var desde = fecha.AddDays(-DiasDeHistorial);
        var filas = await _context.Comandas
            .Where(c => recetas.Contains(c.IdReceta) && c.Fecha < fecha && c.Fecha >= desde
                        && !c.Borrador && c.PorcionesSobrantes != null)
            .Select(c => new { c.IdReceta, c.Fecha, c.Porciones, Sobrantes = c.PorcionesSobrantes!.Value })
            .ToListAsync();

        return filas
            .GroupBy(f => f.IdReceta)
            .ToDictionary(
                receta => receta.Key,
                receta => receta
                    // Dos comandas de lo mismo en un día son una sola cocinada
                    .GroupBy(f => f.Fecha)
                    .OrderByDescending(d => d.Key)
                    .Take(3)
                    .Select(d => new ServicioAnterior(d.Key, d.Sum(f => f.Porciones), d.Sum(f => f.Sobrantes)))
                    .ToList());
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
