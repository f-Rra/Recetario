using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IIngredienteService
{
    /// <summary>Todos los que coinciden: el stock y los combos los necesitan completos.</summary>
    Task<List<IngredienteListaItem>> ListarAsync(string? busqueda, bool soloDeRecetas = false);

    /// <summary>De a una página, para el listado de ingredientes.</summary>
    Task<Paginado<IngredienteListaItem>> ListarPaginadoAsync(string? busqueda, int pagina);
    Task<IngredienteFormViewModel?> ObtenerAsync(int id);

    /// <summary>Ficha del ingrediente sin los precios: esos los trae su propio servicio.</summary>
    Task<IngredienteDetalleViewModel?> ObtenerDetalleAsync(int id);
    Task<List<Unidad>> ListarUnidadesAsync();
    Task<string> GenerarCodigoAsync();
    Task<int> CrearAsync(IngredienteFormViewModel modelo, string usuarioId);

    /// <summary>Edita datos y stock mínimo. El stock actual solo se mueve por movimientos.</summary>
    Task<bool> EditarAsync(IngredienteFormViewModel modelo);

    /// <summary>
    /// Motivo por el que no se puede cambiar la unidad de un ingrediente que ya está en
    /// uso (recetas, stock, precios o historial), o null si el cambio es válido.
    /// </summary>
    Task<string?> ValidarCambioDeUnidadAsync(int id, int idUnidadNueva);

    Task<bool> TieneArticulosAsync(int id);

    /// <returns>null si se eliminó; mensaje de error si está referenciado o no existe.</returns>
    Task<string?> EliminarAsync(int id);
}
