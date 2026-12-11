using RecetarioMVC.Helpers;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>Una semana de lunes a viernes, como la planilla.</summary>
public class MenuSemanaViewModel
{
    public DateOnly Lunes { get; set; }
    public List<MenuDia> Dias { get; set; } = new();
    public List<MenuRecetaOpcion> Recetas { get; set; } = new();

    public bool Vacia => Dias.All(d => d.Platos.Count == 0);
}

public class MenuDia
{
    public DateOnly Fecha { get; set; }
    public List<MenuPlato> Platos { get; set; } = new();
}

public class MenuPlato
{
    public int IdMenuItem { get; set; }
    public FilaMenu Fila { get; set; }
    public int IdReceta { get; set; }
    public string Receta { get; set; } = string.Empty;
}

/// <summary>Lo que se puede elegir para un casillero: las recetas activas, por sector.</summary>
public class MenuRecetaOpcion
{
    public int IdReceta { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
}

/// <summary>Los reemplazos de platos de una semana, para pasarle a planificación.</summary>
public class MenuCambiosViewModel
{
    public DateOnly Lunes { get; set; }
    public List<MenuCambioItem> Cambios { get; set; } = new();

    /// <summary>El mismo aviso como texto, para pegar en un mensaje.</summary>
    public string Texto()
    {
        if (Cambios.Count == 0)
            return string.Empty;

        var lineas = new List<string> { $"Cambios de menú · semana del {Lunes:d 'de' MMMM}" };
        foreach (var dia in Cambios.GroupBy(c => c.Fecha))
        {
            lineas.Add(string.Empty);
            lineas.Add(char.ToUpper(dia.Key.ToString("dddd d/M")[0]) + dia.Key.ToString("dddd d/M")[1..]);
            foreach (var c in dia)
                lineas.Add($"- {NombreFila.De(c.Fila)}: {c.Anterior} → {c.Nueva}" + (c.Motivo is null ? "" : $" ({c.Motivo})"));
        }
        return string.Join("\n", lineas);
    }
}

public class MenuCambioItem
{
    public DateOnly Fecha { get; set; }
    public FilaMenu Fila { get; set; }
    public string Anterior { get; set; } = string.Empty;
    public string Nueva { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public DateTime Registrado { get; set; }
    public string Usuario { get; set; } = string.Empty;
}

/// <summary>El formulario para reemplazar un plato del menú.</summary>
public class MenuReemplazoViewModel
{
    public int IdMenuItem { get; set; }
    public DateOnly Fecha { get; set; }
    public FilaMenu Fila { get; set; }
    public string Actual { get; set; } = string.Empty;
    public List<MenuRecetaOpcion> Recetas { get; set; } = new();
}
