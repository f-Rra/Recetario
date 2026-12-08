using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>La pantalla del bodeguero: lo que hay que entregar hoy.</summary>
public class BodegaViewModel
{
    public List<ComandaPorEntregar> Pendientes { get; set; } = new();
    public int EntregadasHoy { get; set; }
}

public class ComandaPorEntregar
{
    public int IdComanda { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public int Porciones { get; set; }
    public List<IngredientePorEntregar> Ingredientes { get; set; } = new();
}

public class IngredientePorEntregar
{
    public int IdIngredienteComanda { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;
    public Deposito Deposito { get; set; }

    /// <summary>Lo que hay en stock ahora: avisa en pantalla si no alcanza.</summary>
    public decimal Stock { get; set; }

    public bool Alcanza => Stock >= Cantidad;
}
