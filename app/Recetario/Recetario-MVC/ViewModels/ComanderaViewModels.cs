using System.ComponentModel.DataAnnotations;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

/// <summary>
/// Pedido que el cocinero arma en pantalla. Vive en la sesión hasta que se
/// genera (equivale al BindingList del ucDashboardCocina).
/// </summary>
public class CarritoComanda
{
    /// <summary>La proyección de comensales: es la cantidad de cada receta mientras no tenga la suya.</summary>
    public int Comensales { get; set; }

    /// <summary>El día para el que se arma; sin elegir, el próximo día hábil.</summary>
    public DateOnly? Fecha { get; set; }
    public List<CarritoItem> Items { get; set; } = new();

    public bool EstaVacio => Items.Count == 0;

    /// <summary>
    /// Lo que se sugiere para una receta: la parte que suele elegirla de los proyectados
    /// (redondeada para arriba, que es más seguro que quedarse corto). Sin porcentaje, todos.
    /// </summary>
    public int ComensalesSugeridos(CarritoItem item) =>
        item.PorcentajeEleccion is int porcentaje
            ? Math.Max(1, (int)Math.Ceiling(Comensales * porcentaje / 100m))
            : Comensales;

    /// <summary>Para cuántos se cocina una receta: su estimado, o si no lo sugerido.</summary>
    public int ComensalesDe(CarritoItem item) => item.Comensales ?? ComensalesSugeridos(item);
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

    /// <summary>
    /// Cuántos comensales se estiman para esta receta. No todos eligen todo (en el menú del día,
    /// una parte pide cada opción), así que no siempre coincide con la proyección. Null es
    /// "lo que sugiere la proyección".
    /// </summary>
    public int? Comensales { get; set; }

    /// <summary>Del catálogo: qué parte de los comensales suele elegirla, para sugerir el estimado.</summary>
    public int? PorcentajeEleccion { get; set; }

    public List<ModificacionCarrito> Modificaciones { get; set; } = new();
}

/// <summary>
/// Modificación pendiente sobre una receta del carrito.
/// <see cref="Cantidad"/> en null significa "la que tenga el ingrediente
/// original en la receta escalada": así el cocinero no ingresa números al
/// sustituir o quitar, y el valor sigue siendo correcto aunque cambie
/// la cantidad de comensales después.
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

public class ComanderaViewModel
{
    public string? Busqueda { get; set; }
    public int? IdClasificacion { get; set; }
    public List<RecetaCatalogoItem> Catalogo { get; set; } = new();
    public CarritoComanda Carrito { get; set; } = new();

    /// <summary>Responsable de cada receta del carrito: el elegido, o el de su sector.</summary>
    public Dictionary<int, ResponsableAsignado> Responsables { get; set; } = new();

    /// <summary>Todas las personas, para cambiar quién hace una receta.</summary>
    public List<ResponsableOpcion> Opciones { get; set; } = new();

    /// <summary>Ingredientes de cada receta del carrito, para los selects del modal.</summary>
    public Dictionary<int, List<IngredienteEscaladoItem>> IngredientesPorItem { get; set; } = new();

    /// <summary>Lo que anda mal en el pedido tal como está, antes de generarlo.</summary>
    public RevisionComanda Revision { get; set; } = new();
}

/// <summary>Quién va a hacer una receta del carrito y si lo eligió el cocinero.</summary>
public class ResponsableAsignado
{
    public int IdPersona { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>True si se cambió a mano; false si salió del sector de la receta.</summary>
    public bool Elegido { get; set; }
}

/// <summary>Una persona que se puede elegir como responsable de una receta.</summary>
public class ResponsableOpcion
{
    public int IdPersona { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<int> IdsSectores { get; set; } = new();
}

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

public class RecetaCatalogoItem : IRecetaBuscada
{
    public int IdReceta { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;

    /// <summary>Para el punto de color por sector en el catálogo.</summary>
    public int IdClasificacion { get; set; }

    public int PorcionesBase { get; set; }
    public bool EnCarrito { get; set; }

    public int CantidadIngredientes { get; set; }
    public int CantidadPasos { get; set; }

    /// <summary>
    /// Ingrediente por el que la receta apareció en la búsqueda, cuando no
    /// coincidió por nombre ni por código. Null si coincidió por lo obvio.
    /// </summary>
    public string? IngredienteCoincidente { get; set; }

    public bool Completa => CantidadIngredientes > 0 && CantidadPasos > 0;

    /// <summary>Qué le falta a la receta, para el título del aviso.</summary>
    public string Advertencia => (CantidadIngredientes, CantidadPasos) switch
    {
        (0, 0) => "No tiene ingredientes ni procedimiento cargados",
        (0, _) => "No tiene ingredientes cargados",
        (_, 0) => "No tiene procedimiento cargado",
        _ => string.Empty
    };
}

/// <summary>Ingrediente de la receta seleccionada, escalado a los comensales.</summary>
public class IngredientePreviewItem
{
    public int IdIngrediente { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;

    /// <summary>Cantidad ya formateada para mostrar (el JS solo la imprime).</summary>
    public string CantidadTexto { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;
    public bool Alcanza { get; set; }
}

public class IngredientesPreviewViewModel
{
    public string Receta { get; set; } = string.Empty;
    public int Comensales { get; set; }
    public List<IngredientePreviewItem> Ingredientes { get; set; } = new();
}

// ---------- Modificación ----------

public class ModificacionComanderaForm
{
    public int IdReceta { get; set; }

    [Required(ErrorMessage = "Elegí el tipo de modificación.")]
    public TipoModificacion? Tipo { get; set; }

    /// <summary>Ingrediente de la receta a sustituir o quitar.</summary>
    public int? IdIngredienteOriginal { get; set; }

    /// <summary>Ingrediente que reemplaza o se agrega.</summary>
    public int? IdIngredienteReemplazo { get; set; }

    /// <summary>Solo para adición (o sustitución entre unidades distintas).</summary>
    public decimal? Cantidad { get; set; }
}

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

/// <summary>
/// Lo que le pasa al pedido antes de generarlo. Se calcula al pintar la
/// comandera para avisar mientras se arma, y es lo mismo que revisa
/// <c>GenerarAsync</c> al confirmar.
/// </summary>
public class RevisionComanda
{
    /// <summary>
    /// Ingredientes cuyo stock hoy no alcanza. Avisa, no bloquea: la comanda queda pendiente y
    /// la mercadería puede llegar antes de entregarla. El que decide es el control al entregar.
    /// </summary>
    public List<FaltanteStock> Faltantes { get; set; } = new();

    /// <summary>Recetas del carrito sin ingredientes o sin procedimiento: avisan, no bloquean.</summary>
    public List<string> Incompletas { get; set; } = new();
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
    public int Comensales { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public List<SeccionComandaPdf> Secciones { get; set; } = new();
}

public class SeccionComandaPdf
{
    public string Receta { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string Responsable { get; set; } = string.Empty;

    /// <summary>Para cuántos se cocina esta receta; 0 si la hoja no lo indica y vale el de la comanda.</summary>
    public int Comensales { get; set; }

    /// <summary>Ingredientes con las modificaciones ya aplicadas.</summary>
    public List<IngredienteEscaladoItem> Ingredientes { get; set; } = new();

    /// <summary>Detalle de qué se cambió respecto de la receta original.</summary>
    public List<string> Modificaciones { get; set; } = new();

    public List<PasoItem> Pasos { get; set; } = new();
}
