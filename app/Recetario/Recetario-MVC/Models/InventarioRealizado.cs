namespace RecetarioMVC.Models;

/// <summary>
/// Un inventario terminado de un depósito. Deja constancia de cuándo se hizo y quién lo cerró,
/// aunque todo haya coincidido y no haya generado ningún ajuste: es el punto desde el que se cuenta
/// lo que entró y salió hasta el próximo.
/// </summary>
public class InventarioRealizado
{
    public int IdInventario { get; set; }
    public Deposito Deposito { get; set; }
    public DateTime Fecha { get; set; }
    public string UsuarioId { get; set; } = string.Empty;

    /// <summary>Cuántos ingredientes se contaron.</summary>
    public int Contados { get; set; }

    /// <summary>Cuántos de los contados no coincidían y se ajustaron.</summary>
    public int Ajustados { get; set; }

    public ApplicationUser Usuario { get; set; } = null!;

    public ICollection<InventarioDetalle> Detalles { get; set; } = [];
}
