using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>La pantalla del bodeguero: lo que hay que entregar hoy.</summary>
public class BodegaViewModel
{
    public List<ComandaPorEntregar> Pendientes { get; set; } = new();
    /// <summary>Las ya entregadas de hoy en adelante: se suele entregar el día anterior.</summary>
    public int YaEntregadas { get; set; }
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

    /// <summary>Lo que ya hay abierto en la cocina de entregas anteriores.</summary>
    public List<SobranteEnLugar> EnCocina { get; set; } = new();
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;
    public Deposito Deposito { get; set; }

    /// <summary>Lo que hay en stock ahora: avisa en pantalla si no alcanza.</summary>
    public decimal Stock { get; set; }

    /// <summary>Tamaño del envase cerrado del ingrediente, si lo tiene.</summary>
    public decimal? TamanoEnvase { get; set; }

    /// <summary>Lo que se propone entregar: lo pedido llevado a envases enteros, si los hay.</summary>
    public decimal Sugerida => Helpers.Envases.Entregable(Cantidad, TamanoEnvase);

    public bool Alcanza => Stock >= Sugerida;
}

public record SobranteEnLugar(LugarSobrante Lugar, decimal Cantidad);
