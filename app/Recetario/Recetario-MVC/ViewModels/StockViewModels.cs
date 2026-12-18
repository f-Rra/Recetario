using System.ComponentModel.DataAnnotations;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>
/// La pantalla de stock: la lista ya filtrada y cuántos hay de cada estado.
/// Los números cuentan lo que devuelve la búsqueda, sin el filtro de estado,
/// para que cada filtro diga cuánto va a mostrar.
/// </summary>
public class StockPaginaViewModel
{
    public string? Busqueda { get; set; }
    public string? Estado { get; set; }
    public List<IngredienteListaItem> Lista { get; set; } = new();
    public int Total { get; set; }
    public int Bajos { get; set; }
    public int Criticos { get; set; }
}

public class MovimientoFormViewModel
{
    [Required(ErrorMessage = "Elegí un ingrediente.")]
    public int? IdIngrediente { get; set; }

    [Required(ErrorMessage = "Elegí el tipo de movimiento.")]
    [Display(Name = "Tipo")]
    public TipoMovimiento? Tipo { get; set; }

    /// <summary>Para entrada/salida es la cantidad; para ajuste, el stock contado.</summary>
    [Required(ErrorMessage = "Ingresá la cantidad.")]
    [Range(0, 999999, ErrorMessage = "La cantidad no puede ser negativa.")]
    [Display(Name = "Cantidad")]
    public decimal? Cantidad { get; set; }

    [StringLength(255, ErrorMessage = "Máximo {1} caracteres.")]
    [Display(Name = "Observaciones")]
    public string? Observaciones { get; set; }
}

public class MovimientoHistorialItem
{
    public DateTime Fecha { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public TipoMovimiento Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
}

public class HistorialFiltrosViewModel
{
    public int? IdIngrediente { get; set; }
    public TipoMovimiento? Tipo { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public Paginado<MovimientoHistorialItem> Movimientos { get; set; } = new();
}

// ---------- Inventario por depósito ----------

public class InventarioViewModel
{
    public Deposito Deposito { get; set; }
    public List<InventarioItem> Ingredientes { get; set; } = new();

    /// <summary>
    /// Si el stock de algún ingrediente contado ya no es el que se mostró al revisar (hubo una
    /// entrega o un movimiento en el medio): las diferencias que se aprobaron ya no son esas.
    /// </summary>
    public bool ElStockCambio(IEnumerable<InventarioItem> vistos)
    {
        var actual = Ingredientes.ToDictionary(i => i.IdIngrediente, i => i.StockActual);
        return vistos.Any(v => actual.TryGetValue(v.IdIngrediente, out var stock) && stock != v.StockActual);
    }
}

public class InventarioItem
{
    public int IdIngrediente { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Ingrediente { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;

    /// <summary>Lo que dice el sistema.</summary>
    public decimal StockActual { get; set; }

    /// <summary>Lo que se contó. En blanco significa "no lo conté": no se toca.</summary>
    public decimal? Contado { get; set; }

    /// <summary>Contado menos lo del sistema: negativo es que falta, positivo que sobra.</summary>
    public decimal? Diferencia => Contado is null ? null : Math.Round(Contado.Value, 4) - StockActual;
}
