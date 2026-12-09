namespace RecetarioMVC.Models;

/// <summary>
/// Lo que se espera recibir un día de un rubro: el papel que el administrativo le da al bodeguero.
/// No mueve el stock: entra cuando se controla lo que llegó de verdad.
/// </summary>
public class Ingreso
{
    public int IdIngreso { get; set; }
    public DateOnly Fecha { get; set; }
    public Rubro Rubro { get; set; }
    public string UsuarioId { get; set; } = string.Empty;

    public ApplicationUser Usuario { get; set; } = null!;
    public ICollection<IngresoDetalle> Detalles { get; set; } = new List<IngresoDetalle>();
}
