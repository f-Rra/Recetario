namespace RecetarioMVC.Models;

/// <summary>
/// Un plato del menú que se sustituyó por otro (porque no llegó la mercadería, por ejemplo). Queda
/// registrado para avisarle a planificación, que es quien tiene el menú original.
/// </summary>
public class MenuCambio
{
    public int IdMenuCambio { get; set; }

    /// <summary>El día del menú que cambia, no cuándo se registró.</summary>
    public DateOnly Fecha { get; set; }
    public FilaMenu Fila { get; set; }
    public int IdRecetaAnterior { get; set; }
    public int? IdRecetaNueva { get; set; }
    public string? Motivo { get; set; }
    public DateTime Registrado { get; set; }
    public string UsuarioId { get; set; } = string.Empty;

    public Receta RecetaAnterior { get; set; } = null!;
    /// <summary>Null si el plato se sacó sin poner otro.</summary>
    public Receta? RecetaNueva { get; set; }
    public ApplicationUser Usuario { get; set; } = null!;
}
