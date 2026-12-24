using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>La pantalla del bodeguero: lo que hay que entregar hoy.</summary>
public class BodegaViewModel
{
    public List<ComandaPorEntregar> Pendientes { get; set; } = new();
    /// <summary>Las ya entregadas de hoy en adelante: se suele entregar el día anterior.</summary>
    public List<ComandaPorEntregar> Entregadas { get; set; } = new();
    public int YaEntregadas => Entregadas.Count;
}

public class ComandaPorEntregar
{
    public int IdComanda { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public int Porciones { get; set; }
    public DateOnly Fecha { get; set; }
    public List<IngredientePorEntregar> Ingredientes { get; set; } = new();
}

public class IngredientePorEntregar
{
    public int IdIngredienteComanda { get; set; }
    public int IdIngrediente { get; set; }

    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;
    public Deposito Deposito { get; set; }

    /// <summary>Lo que hay en stock ahora: avisa en pantalla si no alcanza.</summary>
    public decimal Stock { get; set; }

    /// <summary>Tamaño del envase cerrado del ingrediente, si lo tiene.</summary>
    public decimal? TamanoEnvase { get; set; }

    /// <summary>Lo que salió de la bodega; null mientras no se entregó.</summary>
    public decimal? Entregado { get; set; }

    /// <summary>Lo que se propone entregar: lo pedido llevado a envases enteros, si los hay.</summary>
    public decimal Sugerida => Helpers.Envases.Entregable(Cantidad, TamanoEnvase);

    public bool Alcanza => Stock >= Sugerida;
}

/// <summary>Un ticket de la pantalla del celular: una receta por entregar o un ingreso por recibir.</summary>
public record TicketBodega(
    int Id, string Titulo, string Sector, DateOnly Fecha, bool Cerrado, bool Atrasado, List<LineaBodega> Lineas);

/// <param name="Cantidad">Lo que se propone o, si el ticket está cerrado, lo que salió o entró.</param>
/// <param name="Stock">Solo al entregar: no se puede sacar más que esto.</param>
public record LineaBodega(
    int Id, int IdIngrediente, string Nombre, string Unidad, decimal Cantidad, decimal? Stock = null, string? Nota = null);
