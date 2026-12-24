using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IComandaService
{
    // ---------- Comandera ----------

    /// <summary>Catálogo de recetas activas, filtrable por texto y clasificación.</summary>
    Task<List<RecetaCatalogoItem>> ListarCatalogoAsync(string? busqueda, int? idClasificacion);

    /// <summary>Ingredientes de una receta escalados a las porciones, con estado de stock.</summary>
    Task<IngredientesPreviewViewModel?> ObtenerIngredientesPreviewAsync(int idReceta, int porciones);

    /// <summary>Le pone a cada receta del carrito lo que se cocinó la última vez, mirado desde esa fecha.</summary>
    Task CompletarPorcionesAsync(CarritoComanda carrito, DateOnly fecha);

    /// <summary>Datos mínimos de la receta para sumarla al carrito. Null si no existe o está inactiva.</summary>
    Task<CarritoItem?> ObtenerParaCarritoAsync(int idReceta);

    /// <summary>Ingredientes que la receta tiene hoy (para elegir cuál sustituir o quitar).</summary>
    Task<List<IngredienteEscaladoItem>> ListarIngredientesDeRecetaAsync(int idReceta);

    /// <summary>Responsable de cada receta del carrito: el que se eligió, o el de su sector.</summary>
    Task<Dictionary<int, ResponsableAsignado>> ResolverResponsablesAsync(CarritoComanda carrito);

    /// <summary>Todas las personas cargadas, para elegir quién hace una receta.</summary>
    Task<List<ResponsableOpcion>> ListarResponsablesPosiblesAsync();

    /// <summary>
    /// Faltantes de stock y recetas incompletas del pedido tal como está, sin
    /// generarlo: es lo que se avisa mientras se arma la comanda.
    /// </summary>
    Task<RevisionComanda> RevisarAsync(CarritoComanda carrito);

    /// <summary>
    /// Registra el pedido completo, pendiente de entrega: una comanda por receta con sus
    /// ingredientes y modificaciones, y devuelve el PDF. No toca el stock: baja al entregar.
    /// </summary>
    Task<ResultadoGeneracion> GenerarAsync(CarritoComanda carrito, string usuarioId, bool borrador = false);

    /// <summary>
    /// Vuelve a calcular ingredientes, modificaciones y pasos de una comanda para esas porciones.
    /// </summary>
    Task RehacerAsync(Comanda comanda, int porciones, List<ModificacionCarrito> modificaciones);

    Task<List<Clasificacion>> ListarClasificacionesAsync();
    Task<List<Ingrediente>> ListarIngredientesAsync();

    // ---------- Consulta ----------

    /// <summary>Comandas generadas, filtrables por rango de fechas y receta, de a una página.</summary>
    Task<Paginado<ComandaListaItem>> ListarAsync(
        DateOnly? desde, DateOnly? hasta, int? idReceta, int pagina = 1);
    Task<ComandaDetalleViewModel?> ObtenerDetalleAsync(int idComanda);
}
