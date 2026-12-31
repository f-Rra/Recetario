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
    public Dictionary<TipoMovimiento, int> Conteos { get; set; } = [];
}

// ---------- Inventario por depósito ----------

public class InventarioViewModel
{
    public Deposito Deposito { get; set; }
    public List<InventarioItem> Ingredientes { get; set; } = new();

    /// <summary>Cuándo se hizo el último inventario de este depósito. Null si nunca se hizo.</summary>
    public DateOnly? UltimoInventario { get; set; }

    /// <summary>
    /// Desde cuándo se cuenta lo que entró y salió: el último inventario o, si todavía no hubo
    /// ninguno, los últimos 30 días.
    /// </summary>
    public DateOnly Desde { get; set; }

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

    public Proveedor? Proveedor { get; set; }

    /// <summary>Lo que dice el sistema.</summary>
    public decimal StockActual { get; set; }

    /// <summary>Lo que había al empezar el período: el stock de hoy sin lo que entró y con lo que salió.</summary>
    public decimal Inicial => StockActual - Entro + Salio;

    /// <summary>Lo que entró desde el último inventario.</summary>
    public decimal Entro { get; set; }

    /// <summary>Lo que salió desde el último inventario.</summary>
    public decimal Salio { get; set; }

    /// <summary>Los movimientos del período, del más viejo al más nuevo, para explicar una diferencia.</summary>
    public List<MovimientoDelPeriodo> Movimientos { get; set; } = new();

    /// <summary>Lo que se contó. En blanco significa "no lo conté": no se toca.</summary>
    public decimal? Contado { get; set; }

    /// <summary>Contado menos lo del sistema: negativo es que falta, positivo que sobra.</summary>
    public decimal? Diferencia => Contado is null ? null : Math.Round(Contado.Value, 4) - StockActual;
}

/// <summary>Un movimiento que ocurrió desde el último inventario.</summary>
public class MovimientoDelPeriodo
{
    public DateTime Fecha { get; set; }
    public TipoMovimiento Tipo { get; set; }

    /// <summary>La cantidad movida; en un ajuste, el valor que quedó.</summary>
    public decimal Cantidad { get; set; }
}
