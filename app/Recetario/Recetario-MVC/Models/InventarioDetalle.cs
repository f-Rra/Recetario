namespace RecetarioMVC.Models;

/// <summary>
/// Un ingrediente contado en un inventario: cuánto decía el sistema y cuánto había. Se guardan
/// también los que coinciden, para saber en cuántos inventarios dio diferencia cada uno.
/// </summary>
public class InventarioDetalle
{
    public int IdInventarioDetalle { get; set; }
    public int IdInventario { get; set; }
    public int IdIngrediente { get; set; }
    public int IdUnidad { get; set; }

    /// <summary>Lo que decía el sistema antes de ajustar.</summary>
    public decimal Sistema { get; set; }

    public decimal Contado { get; set; }

    public InventarioRealizado Inventario { get; set; } = null!;
    public Ingrediente Ingrediente { get; set; } = null!;
    public Unidad Unidad { get; set; } = null!;
}
