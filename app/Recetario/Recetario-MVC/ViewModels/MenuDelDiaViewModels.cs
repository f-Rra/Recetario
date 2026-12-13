namespace RecetarioMVC.ViewModels;

/// <summary>La pantalla de inicio: lo que se cocina hoy y qué ya entregó la bodega.</summary>
public class MenuDelDiaViewModel
{
    public DateOnly Fecha { get; set; }

    /// <summary>Entradas, plato principal, parrilla y opcionales.</summary>
    public List<TarjetaDelDia> Tarjetas { get; set; } = new();

    /// <summary>Ensaladas y pastelería, que separan las fijas de las elaboradas.</summary>
    public List<SectorDelDia> Sectores { get; set; } = new();

    public int Recetas => Platos.Count();
    public int Porciones => Platos.Sum(p => p.Porciones);

    private IEnumerable<PlatoDelDia> Platos =>
        Tarjetas.SelectMany(t => t.Platos).Concat(Sectores.SelectMany(s => s.Fijas.Concat(s.Elaboradas)));
}

public record TarjetaDelDia(string Titulo, List<PlatoDelDia> Platos);

public record SectorDelDia(string Titulo, List<PlatoDelDia> Fijas, List<PlatoDelDia> Elaboradas);

public class PlatoDelDia
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Qué es dentro de su tarjeta (Principal, Guarnición, Salsa); null si sobra decirlo.</summary>
    public string? Rotulo { get; set; }

    public bool Vegetariano { get; set; }
    public int Porciones { get; set; }

    /// <summary>La bodega ya entregó la mercadería de todas sus comandas.</summary>
    public bool Entregado { get; set; }

    /// <summary>El plato del menú original al que reemplazó, si hubo un cambio.</summary>
    public string? Reemplaza { get; set; }
}
