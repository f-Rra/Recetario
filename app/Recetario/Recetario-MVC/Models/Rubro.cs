namespace RecetarioMVC.Models;

/// <summary>La primera división de la planilla de inventario: Almacén, Bebidas, Limpieza...</summary>
public class Rubro
{
    public int IdRubro { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>La posición en la planilla, que es el orden en que se recorre al contar.</summary>
    public int Orden { get; set; }

    public List<Subrubro> Subrubros { get; set; } = [];
}
