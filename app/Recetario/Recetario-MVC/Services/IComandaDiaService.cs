using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>
/// La comanda de un día: se arma sola desde el menú y las recetas fijas, se ajusta y se imprime.
/// Las operaciones devuelven por qué no se hicieron, o null si salieron bien.
/// </summary>
public interface IComandaDiaService
{
    /// <summary>El día, poniéndolo antes al día con el menú si todavía no pasó.</summary>
    Task<ComandaDiaViewModel> ObtenerAsync(DateOnly fecha, string usuarioId);

    Task<string?> CambiarPorcionesAsync(int idComanda, int porciones);
    Task<string?> CambiarResponsableAsync(int idComanda, int idPersona);

    /// <summary>Cambia los ingredientes solo para ese día; la receta no se toca.</summary>
    Task<string?> ModificarAsync(int idComanda, IReadOnlyList<LineaForm> lineas);

    Task<string?> CambiarRecetaAsync(int idComanda, int idRecetaNueva, string? motivo, string usuarioId);
    Task<string?> QuitarAsync(int idComanda, string usuarioId);
    Task<string?> AgregarAsync(DateOnly fecha, int idReceta, string usuarioId);

    /// <summary>Las hojas de cocina y la del bodeguero en un PDF, y marca lo impreso.</summary>
    Task<Impresion> ImprimirAsync(DateOnly fecha, bool soloLoQueCambio, string usuario);
}
