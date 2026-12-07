namespace RecetarioMVC.Models;

/// <summary>
/// Responsable de uno o varios sectores de cocina (el ayudante que hace las
/// guarniciones y la parrilla, por ejemplo). En el schema viejo esta tabla también
/// respaldaba a los usuarios del sistema; ahora los usuarios son
/// ApplicationUser (Identity) y Persona queda solo para las comandas.
/// </summary>
public class Persona
{
    public int IdPersona { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Telefono { get; set; }

    /// <summary>Los sectores que cubre. Sin ninguno, no se le asigna ninguna comanda.</summary>
    public ICollection<Clasificacion> Sectores { get; set; } = new List<Clasificacion>();

    public string NombreCompleto => $"{Nombre} {Apellido}";
}
