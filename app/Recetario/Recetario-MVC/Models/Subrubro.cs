namespace RecetarioMVC.Models;

/// <summary>La división dentro de un rubro: Almacén tiene Aceites, Arroces, Harinas...</summary>
public class Subrubro
{
    public int IdSubrubro { get; set; }
    public int IdRubro { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }

    public Rubro Rubro { get; set; } = null!;
}
