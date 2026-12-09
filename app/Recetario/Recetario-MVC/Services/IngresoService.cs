using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class IngresoService : IIngresoService
{
    private const decimal CantidadMaxima = 999999m;

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public IngresoService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public Task<List<IngresoItem>> ListarAsync()
    {
        var desde = _reloj.Hoy().AddDays(-30);

        return _context.Ingresos
            .Where(i => i.Fecha >= desde)
            .OrderByDescending(i => i.Fecha).ThenByDescending(i => i.IdIngreso)
            .Select(i => new IngresoItem
            {
                IdIngreso = i.IdIngreso,
                Fecha = i.Fecha,
                Rubro = i.Rubro,
                Detalles = i.Detalles
                    .OrderBy(d => d.Ingrediente.Descripcion)
                    .Select(d => new IngresoItemDetalle
                    {
                        Ingrediente = d.Ingrediente.Descripcion,
                        CantidadEsperada = d.CantidadEsperada,
                        Unidad = d.Unidad.Abreviatura
                    }).ToList()
            })
            .ToListAsync();
    }

    public Task<List<IngredienteParaIngreso>> ListarIngredientesAsync() =>
        _context.Ingredientes
            .OrderBy(i => i.Descripcion)
            .Select(i => new IngredienteParaIngreso
            {
                IdIngrediente = i.IdIngrediente,
                Descripcion = i.Descripcion,
                Unidad = i.Unidad.Abreviatura
            })
            .ToListAsync();

    public async Task<string?> CrearAsync(IngresoFormViewModel modelo, string usuarioId)
    {
        if (modelo.Fecha is not DateOnly fecha || modelo.Rubro is not Rubro rubro || !Enum.IsDefined(rubro))
            return "Elegí la fecha y el rubro.";

        if (fecha < _reloj.Hoy())
            return "La fecha no puede ser anterior a hoy.";

        var cargados = modelo.Renglones.Where(r => r.IdIngrediente.HasValue || r.Cantidad.HasValue).ToList();

        if (cargados.Count == 0)
            return "Cargá al menos un ingrediente.";

        if (cargados.Any(r => r.IdIngrediente is null || r.Cantidad is null))
            return "Cada renglón necesita el ingrediente y la cantidad.";

        if (cargados.Any(r => r.Cantidad <= 0 || r.Cantidad > CantidadMaxima))
            return "Las cantidades tienen que ser mayores a cero.";

        // El papel puede traer el mismo producto dos veces: se suma
        var cantidades = cargados
            .GroupBy(r => r.IdIngrediente!.Value)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(r => r.Cantidad!.Value), 4));

        var ids = cantidades.Keys.ToList();
        var unidades = await _context.Ingredientes
            .Where(i => ids.Contains(i.IdIngrediente))
            .ToDictionaryAsync(i => i.IdIngrediente, i => i.IdUnidad);

        if (unidades.Count != ids.Count)
            return "Alguno de los ingredientes ya no existe.";

        _context.Ingresos.Add(new Ingreso
        {
            Fecha = fecha,
            Rubro = rubro,
            UsuarioId = usuarioId,
            Detalles = cantidades.Select(c => new IngresoDetalle
            {
                IdIngrediente = c.Key,
                CantidadEsperada = c.Value,
                IdUnidad = unidades[c.Key]
            }).ToList()
        });
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<bool> EliminarAsync(int idIngreso)
    {
        var ingreso = await _context.Ingresos
            .Include(i => i.Detalles)
            .FirstOrDefaultAsync(i => i.IdIngreso == idIngreso);

        if (ingreso is null)
            return false;

        _context.Ingresos.Remove(ingreso);
        await _context.SaveChangesAsync();
        return true;
    }
}
