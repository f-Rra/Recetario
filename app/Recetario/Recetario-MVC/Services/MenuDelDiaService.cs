using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class MenuDelDiaService : IMenuDelDiaService
{
    // Qué sectores junta cada tarjeta, en el orden en que se muestran
    private static readonly (string Titulo, string[] Sectores)[] Tarjetas =
    [
        ("Entradas", ["Entrada"]),
        ("Plato principal", ["Plato Principal", "Guarnición"]),
        ("Parrilla", ["Parrilla"]),
        ("Opcionales", ["Opcional", "Salsa"])
    ];

    private static readonly (string Titulo, string[] Sectores)[] ConFijas =
    [
        ("Ensaladas", ["Ensalada"]),
        ("Pastelería", ["Postre", "Decoración"])
    ];

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public MenuDelDiaService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<MenuDelDiaViewModel> ObtenerHoyAsync()
    {
        var hoy = _reloj.Hoy();

        var comandas = await _context.Comandas
            .Where(c => c.Fecha == hoy)
            .Select(c => new
            {
                c.IdReceta,
                c.Receta.Nombre,
                c.Receta.Fija,
                Sector = c.Receta.Clasificacion.Nombre,
                c.Porciones,
                c.Estado
            })
            .ToListAsync();

        var vegetarianos = await _context.MenuItems
            .Where(m => m.Fecha == hoy && m.Fila == FilaMenu.Vegetariano)
            .Select(m => m.IdReceta)
            .ToListAsync();

        var cambios = await _context.MenuCambios
            .Where(c => c.Fecha == hoy)
            .OrderBy(c => c.Registrado)
            .Select(c => new { c.IdRecetaNueva, Anterior = c.RecetaAnterior.Nombre })
            .ToListAsync();

        // Una receta con dos comandas en el día es un solo plato, entregado recién cuando lo están las dos
        var platos = comandas
            .GroupBy(c => c.IdReceta)
            .Select(g => new
            {
                g.First().Sector,
                g.First().Fija,
                Plato = new PlatoDelDia
                {
                    Nombre = g.First().Nombre,
                    Vegetariano = vegetarianos.Contains(g.Key),
                    Porciones = g.Sum(c => c.Porciones),
                    Entregado = g.All(c => c.Estado == EstadoComanda.Entregada),
                    Reemplaza = cambios.LastOrDefault(c => c.IdRecetaNueva == g.Key)?.Anterior
                }
            })
            .OrderBy(p => p.Plato.Nombre)
            .ToList();

        var modelo = new MenuDelDiaViewModel { Fecha = hoy };

        foreach (var (titulo, sectores) in Tarjetas)
        {
            var propios = platos
                .Where(p => sectores.Contains(p.Sector))
                .OrderBy(p => Array.IndexOf(sectores, p.Sector))
                .ToList();

            foreach (var p in propios)
                p.Plato.Rotulo = p.Plato.Vegetariano ? "Vegetariano"
                    : sectores.Length == 1 ? null
                    : p.Sector == "Plato Principal" ? "Principal"
                    : p.Sector;

            if (propios.Count > 0)
                modelo.Tarjetas.Add(new TarjetaDelDia(titulo, propios.Select(p => p.Plato).ToList()));
        }

        // Un sector que no está en ninguna tarjeta no puede desaparecer de la pantalla
        var conocidos = Tarjetas.Concat(ConFijas).SelectMany(t => t.Sectores).ToHashSet();
        var otros = platos.Where(p => !conocidos.Contains(p.Sector)).Select(p => p.Plato).ToList();
        if (otros.Count > 0)
            modelo.Tarjetas.Add(new TarjetaDelDia("Otros", otros));

        foreach (var (titulo, sectores) in ConFijas)
        {
            var propios = platos.Where(p => sectores.Contains(p.Sector)).ToList();
            if (propios.Count > 0)
                modelo.Sectores.Add(new SectorDelDia(titulo,
                    propios.Where(p => p.Fija).Select(p => p.Plato).ToList(),
                    propios.Where(p => !p.Fija).Select(p => p.Plato).ToList()));
        }

        return modelo;
    }
}
