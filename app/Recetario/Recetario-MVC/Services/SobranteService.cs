using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class SobranteService : ISobranteService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public SobranteService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public Task<List<SobranteItem>> ListarAsync() =>
        _context.Sobrantes
            .Where(s => s.FechaCierre == null)
            .OrderBy(s => s.Lugar).ThenBy(s => s.Fecha).ThenBy(s => s.IdSobrante)
            .Select(s => new SobranteItem
            {
                IdSobrante = s.IdSobrante,
                Ingrediente = s.Ingrediente.Descripcion,
                Cantidad = s.Cantidad,
                Unidad = s.Unidad.Abreviatura,
                Lugar = s.Lugar,
                Fecha = s.Fecha
            })
            .ToListAsync();

    public async Task<string?> CerrarAsync(int idSobrante, CierreSobrante cierre, string usuarioId)
    {
        if (!Enum.IsDefined(cierre))
            return "Indicá si se usó o se tiró.";

        var sobrante = await _context.Sobrantes.FindAsync(idSobrante);

        if (sobrante is null)
            return "Ese sobrante no existe.";

        if (sobrante.FechaCierre is not null)
            return "Ese sobrante ya estaba marcado.";

        sobrante.FechaCierre = _reloj.Ahora();
        sobrante.Cierre = cierre;
        sobrante.CerradoPorId = usuarioId;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return "Otra persona lo acaba de marcar.";
        }

        return null;
    }
}
