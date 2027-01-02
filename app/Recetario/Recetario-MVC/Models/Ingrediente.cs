namespace RecetarioMVC.Models;

public class Ingrediente
{
    public int IdIngrediente { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int IdUnidad { get; set; }
    public Deposito Deposito { get; set; } = Deposito.Bodega;
    public decimal StockActual { get; set; }
    public decimal StockMinimo { get; set; }

    /// <summary>
    /// Tamaño del envase cerrado en la unidad del ingrediente (un pan rallado de 5 kg). Si lo tiene,
    /// la bodega entrega envases enteros. Nulo cuando se entrega a granel.
    /// </summary>
    public decimal? TamanoEnvase { get; set; }

    /// <summary>
    /// De qué proveedor llega (verdulería, secos...), que es lo que dice cuándo es el próximo
    /// ingreso. Null mientras no se sepa.
    /// </summary>
    public Proveedor? Proveedor { get; set; }

    public Unidad Unidad { get; set; } = null!;
    public List<Articulo> Articulos { get; set; } = [];
}
