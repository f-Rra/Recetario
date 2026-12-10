namespace RecetarioMVC.Models;

/// <summary>Un renglón de un ingreso: un ingrediente y cuánto se espera.</summary>
public class IngresoDetalle
{
    public int IdIngresoDetalle { get; set; }
    public int IdIngreso { get; set; }
    public int IdIngrediente { get; set; }
    public decimal CantidadEsperada { get; set; }
    /// <summary>Lo que llegó de verdad; null hasta que se controla. Cero es que no vino.</summary>
    public decimal? CantidadRecibida { get; set; }
    public int IdUnidad { get; set; }

    public Ingreso Ingreso { get; set; } = null!;
    public Ingrediente Ingrediente { get; set; } = null!;
    public Unidad Unidad { get; set; } = null!;
}
