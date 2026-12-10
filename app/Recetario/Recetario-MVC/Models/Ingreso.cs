namespace RecetarioMVC.Models;

/// <summary>
/// Lo que se espera recibir un día de un rubro: el papel que el administrativo le da al bodeguero.
/// No mueve el stock al cargarlo: entra cuando se controla lo que llegó de verdad.
/// </summary>
public class Ingreso
{
    public int IdIngreso { get; set; }
    public DateOnly Fecha { get; set; }
    public Rubro Rubro { get; set; }
    public string UsuarioId { get; set; } = string.Empty;

    /// <summary>Cuándo se controló lo que llegó; null mientras no llegó. Entonces entra el stock.</summary>
    public DateTime? FechaControl { get; set; }
    public string? ControladoPorId { get; set; }

    public ApplicationUser Usuario { get; set; } = null!;
    public ApplicationUser? ControladoPor { get; set; }
    public ICollection<IngresoDetalle> Detalles { get; set; } = new List<IngresoDetalle>();
}
