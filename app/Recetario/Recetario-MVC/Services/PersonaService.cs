using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class PersonaService : IPersonaService
{
    private readonly ApplicationDbContext _context;

    public PersonaService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<PersonaListaItem>> ListarAsync()
    {
        return _context.Personas
            .OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            .Select(p => new PersonaListaItem
            {
                IdPersona = p.IdPersona,
                Nombre = p.Nombre,
                Apellido = p.Apellido,
                NombreCompleto = p.Nombre + " " + p.Apellido,
                Email = p.Email,
                Telefono = p.Telefono,
                IdsSectores = p.Sectores.Select(c => c.IdClasificacion).ToList(),
                Sectores = p.Sectores.OrderBy(c => c.Nombre).Select(c => c.Nombre).ToList(),
                CantidadComandas = _context.Comandas.Count(c => c.IdPersona == p.IdPersona)
            })
            .ToListAsync();
    }

    /// <summary>
    /// Los sectores con quienes los cubren. Vienen todos, también los vacíos:
    /// un sector sin responsable hace fallar la generación de una comanda, así
    /// que tiene que verse antes de que pase.
    /// </summary>
    public async Task<ResponsablesPorSector> ListarPorSectorAsync()
    {
        var personas = await ListarAsync();
        var sectores = await ListarSectoresAsync();

        return new ResponsablesPorSector
        {
            Sectores = sectores
                .Select(c => new SectorConResponsables
                {
                    IdClasificacion = c.IdClasificacion,
                    Nombre = c.Nombre,
                    Responsables = personas.Where(p => p.IdsSectores.Contains(c.IdClasificacion)).ToList()
                })
                .ToList(),
            SinSector = personas.Where(p => p.IdsSectores.Count == 0).ToList()
        };
    }

    public Task<PersonaFormViewModel?> ObtenerAsync(int id)
    {
        return _context.Personas
            .Where(p => p.IdPersona == id)
            .Select(p => new PersonaFormViewModel
            {
                IdPersona = p.IdPersona,
                Nombre = p.Nombre,
                Apellido = p.Apellido,
                Email = p.Email,
                Telefono = p.Telefono,
                IdsSectores = p.Sectores.Select(c => c.IdClasificacion).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public Task<List<Clasificacion>> ListarSectoresAsync() =>
        _context.Clasificaciones.OrderBy(c => c.Nombre).ToListAsync();

    public async Task CrearAsync(PersonaFormViewModel modelo)
    {
        _context.Personas.Add(new Persona
        {
            Nombre = modelo.Nombre.Trim(),
            Apellido = modelo.Apellido.Trim(),
            Email = Limpiar(modelo.Email),
            Telefono = Limpiar(modelo.Telefono),
            Sectores = await BuscarSectoresAsync(modelo.IdsSectores)
        });
        await _context.SaveChangesAsync();
    }

    /// <summary>Solo los sectores que existen: un id inventado se ignora en lugar de romper el guardado.</summary>
    private Task<List<Clasificacion>> BuscarSectoresAsync(List<int> ids) =>
        _context.Clasificaciones.Where(c => ids.Contains(c.IdClasificacion)).ToListAsync();

    public async Task<bool> EditarAsync(PersonaFormViewModel modelo)
    {
        var persona = await _context.Personas
            .Include(p => p.Sectores)
            .FirstOrDefaultAsync(p => p.IdPersona == modelo.IdPersona);
        if (persona is null)
            return false;

        persona.Nombre = modelo.Nombre.Trim();
        persona.Apellido = modelo.Apellido.Trim();
        persona.Email = Limpiar(modelo.Email);
        persona.Telefono = Limpiar(modelo.Telefono);
        persona.Sectores.Clear();
        foreach (var sector in await BuscarSectoresAsync(modelo.IdsSectores))
            persona.Sectores.Add(sector);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<string?> EliminarAsync(int id)
    {
        var persona = await _context.Personas.FindAsync(id);
        if (persona is null)
            return "El responsable no existe.";

        var comandas = await _context.Comandas.IgnoreQueryFilters().CountAsync(c => c.IdPersona == id);
        if (comandas > 0)
            return $"No se puede eliminar: figura como responsable en {comandas} comanda(s).";

        _context.Personas.Remove(persona);
        await _context.SaveChangesAsync();
        return null;
    }

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
