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
