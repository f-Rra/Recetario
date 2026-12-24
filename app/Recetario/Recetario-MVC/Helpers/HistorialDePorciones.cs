using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Helpers;

/// <summary>
/// Cuánto se cocinó de cada receta la última vez. La cocina no calcula las porciones desde la
/// cantidad de comensales: sabe cuántas salen de cada plato según el día.
/// </summary>
public static class HistorialDePorciones
{
    // Más atrás que esto ya no dice nada de lo que se come hoy, y evita leer todo el historial
    private const int DiasQueSeMiran = 90;

    /// <summary>
    /// Los días que se parecen: lunes y miércoles son los de más gente, martes y jueves los de home
    /// office, y el viernes va aparte porque es el de más invitados.
    /// </summary>
    public static bool MismoTipoDeDia(DateOnly a, DateOnly b) => Grupo(a) == Grupo(b);

    private static int Grupo(DateOnly dia) => dia.DayOfWeek switch
    {
        DayOfWeek.Monday or DayOfWeek.Wednesday => 1,
        DayOfWeek.Tuesday or DayOfWeek.Thursday => 2,
        var otro => 10 + (int)otro
    };

    /// <summary>
    /// La última vez que se cocinó cada receta antes de <paramref name="fecha"/>, prefiriendo un día
    /// parecido. Las que no se cocinaron no vienen.
    /// </summary>
    public static async Task<Dictionary<int, UltimaVez>> UltimasPorcionesAsync(
        this ApplicationDbContext context, IReadOnlyCollection<int> recetas, DateOnly fecha)
    {
        var desde = fecha.AddDays(-DiasQueSeMiran);
        var comandas = await context.Comandas
            .Where(c => recetas.Contains(c.IdReceta) && c.Fecha < fecha && c.Fecha >= desde && !c.Borrador)
            .Select(c => new { c.IdReceta, c.Fecha, c.Porciones, c.PorcionesSobrantes })
            .ToListAsync();

        return comandas
            .GroupBy(c => c.IdReceta)
            .ToDictionary(
                receta => receta.Key,
                receta =>
                {
                    // Dos comandas de lo mismo en un día son una sola cocinada
                    var dias = receta.GroupBy(c => c.Fecha)
                        .Select(d => new UltimaVez(
                            d.Key,
                            d.Sum(c => c.Porciones),
                            d.All(c => c.PorcionesSobrantes is null) ? null : d.Sum(c => c.PorcionesSobrantes ?? 0),
                            MismoTipoDeDia(d.Key, fecha)))
                        .OrderByDescending(d => d.Fecha)
                        .ToList();

                    return dias.FirstOrDefault(d => d.MismoTipoDeDia) ?? dias[0];
                });
    }
}
