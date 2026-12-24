using System.ComponentModel.DataAnnotations;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>
/// Pedido que el cocinero arma en pantalla. Vive en la sesión hasta que se
/// genera (equivale al BindingList del ucDashboardCocina).
/// </summary>
public class CarritoComanda
{
    /// <summary>El día para el que se arma; sin elegir, el próximo día hábil.</summary>
    public DateOnly? Fecha { get; set; }
    public List<CarritoItem> Items { get; set; } = new();

    public bool EstaVacio => Items.Count == 0;
}

public class CarritoItem
{
    public int IdReceta { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;
    public int IdClasificacion { get; set; }
    public int PorcionesBase { get; set; }

    /// <summary>
    /// Quién la hace, si el cocinero lo cambió. Null es "el de siempre": el primero que cubre el
    /// sector. Los opcionales se reparten según el día, así que se elige al armar la comanda.
    /// </summary>
    public int? IdPersonaElegida { get; set; }

    /// <summary>Las porciones que escribió el cocinero; null es "las de la última vez".</summary>
    public int? Porciones { get; set; }

    /// <summary>Lo que se cocinó la última vez, según la fecha de la comanda.</summary>
    public UltimaVez? UltimaVez { get; set; }

    /// <summary>
    /// Para cuántas porciones se cocina. Null si no se escribieron y nunca se hizo en un día
    /// parecido: ahí no se adivina, se pide.
    /// </summary>
    public int? PorcionesDe => Porciones ?? (UltimaVez is { MismoTipoDeDia: true } ultima ? ultima.Porciones : null);

    public List<ModificacionCarrito> Modificaciones { get; set; } = new();
}

/// <summary>Cuándo se cocinó una receta por última vez, cuánto y cuánto sobró.</summary>
public record UltimaVez(DateOnly Fecha, int Porciones, int? Sobraron, bool MismoTipoDeDia);

/// <summary>
/// Modificación pendiente sobre una receta del carrito.
/// <see cref="Cantidad"/> en null significa "la que tenga el ingrediente
/// original en la receta escalada": así el cocinero no ingresa números al
/// sustituir o quitar, y el valor sigue siendo correcto aunque cambie
/// las porciones después.
/// </summary>
public class ModificacionCarrito
{
    public TipoModificacion Tipo { get; set; }
    public int? IdIngredienteOriginal { get; set; }
    public string? NombreOriginal { get; set; }
    public int? IdIngredienteReemplazo { get; set; }
    public string? NombreReemplazo { get; set; }
    public decimal? Cantidad { get; set; }
    public string? Unidad { get; set; }

    public string Descripcion => Tipo switch
    {
        TipoModificacion.Sustitucion => $"Sustituir {NombreOriginal} por {NombreReemplazo}",
        TipoModificacion.Adicion =>
            $"Agregar {NombreReemplazo} ({Helpers.FormatoCantidad.Formatear(Cantidad ?? 0, Unidad ?? "")})",
        _ => $"Quitar {NombreOriginal}"
    };
}

// ---------- Pantalla ----------

/// <summary>
/// Receta que salió de una búsqueda y puede necesitar explicar por qué
/// apareció. La implementan el catálogo de la comandera y el listado.
/// </summary>
public interface IRecetaBuscada
{
    int IdReceta { get; }
    string Nombre { get; }
    string Codigo { get; }
    string? IngredienteCoincidente { get; set; }
}

// ---------- Modificación ----------

// ---------- Revisión previa ----------

/// <summary>Ingrediente que no alcanza para el pedido tal como está armado.</summary>
public class FaltanteStock
{
    public int IdIngrediente { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Necesario { get; set; }
    public decimal Disponible { get; set; }
    public string Unidad { get; set; } = string.Empty;

    public string NecesarioTexto => Helpers.FormatoCantidad.Formatear(Necesario, Unidad);
    public string DisponibleTexto => Helpers.FormatoCantidad.Formatear(Disponible, Unidad);

    public string Descripcion => $"{Ingrediente}: se necesitan {NecesarioTexto} y hay {DisponibleTexto}.";
}

/// <summary>Resultado de generar el pedido.</summary>
public class ResultadoGeneracion
{
    public List<int> IdsComandas { get; set; } = new();

    /// <summary>Contenido listo para armar el PDF.</summary>
    public List<SeccionComandaPdf> Secciones { get; set; } = new();

    public string? Error { get; set; }

    public bool Ok => Error is null;
}

/// <summary>Resultado de confirmar o entregar una comanda.</summary>
public class ResultadoEntrega
{
    public string? Error { get; set; }

    /// <summary>Ingredientes cuyo stock no alcanza para entregar; si hay alguno, no se entregó nada.</summary>
    public List<FaltanteStock> Faltantes { get; set; } = new();

    public bool Ok => Error is null && Faltantes.Count == 0;

    public static ResultadoEntrega Fallo(string error) => new() { Error = error };
}

// ---------- PDF ----------

public class ComandaPdfViewModel
{
    public DateOnly Fecha { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public List<SeccionComandaPdf> Secciones { get; set; } = new();
}

public class SeccionComandaPdf
{
    public string Receta { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string Responsable { get; set; } = string.Empty;

    public int Porciones { get; set; }

    /// <summary>Ingredientes con las modificaciones ya aplicadas.</summary>
    public List<IngredienteEscaladoItem> Ingredientes { get; set; } = new();

    /// <summary>Detalle de qué se cambió respecto de la receta original.</summary>
    public List<string> Modificaciones { get; set; } = new();

    public List<PasoItem> Pasos { get; set; } = new();
}
