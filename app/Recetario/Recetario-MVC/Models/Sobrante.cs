namespace RecetarioMVC.Models;

/// <summary>
/// Lo que la bodega entregó de más (el envase de 5 kg cuando hacían falta 2) y quedó en la cocina.
/// No es stock: no se cuenta en el inventario. Sirve para saber que está antes de pedir de nuevo.
/// </summary>
public class Sobrante
{
    public int IdSobrante { get; set; }
    public int IdIngrediente { get; set; }
    public int IdUnidad { get; set; }
    public decimal Cantidad { get; set; }
    public LugarSobrante Lugar { get; set; }
    public int IdComanda { get; set; }
    public DateTime Fecha { get; set; }
    public string UsuarioId { get; set; } = string.Empty;

    /// <summary>Cuándo se terminó o se tiró; null mientras está en la cocina.</summary>
    public DateTime? FechaCierre { get; set; }
    public CierreSobrante? Cierre { get; set; }
    public string? CerradoPorId { get; set; }

    public ApplicationUser? CerradoPor { get; set; }
    public Ingrediente Ingrediente { get; set; } = null!;
    public Unidad Unidad { get; set; } = null!;
    public Comanda Comanda { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;
}
