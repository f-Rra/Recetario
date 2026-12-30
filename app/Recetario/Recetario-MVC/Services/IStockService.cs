using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IStockService
{
    /// <summary>
    /// Registra un movimiento manual y actualiza el stock en una transacción.
    /// Entrada suma, salida resta (no puede superar el stock), ajuste setea el valor.
    /// Reemplaza a trg_ActualizarStockMovimiento.
    /// </summary>
    /// <returns>null si se registró; mensaje de error si no.</returns>
    Task<string?> RegistrarMovimientoAsync(MovimientoFormViewModel modelo, string usuarioId);

    /// <summary>Historial con filtros, más reciente primero, de a una página.</summary>
    /// <summary>Cuántos movimientos hay de cada tipo con esos filtros.</summary>
    Task<Dictionary<TipoMovimiento, int>> ContarPorTipoAsync(int? idIngrediente, DateOnly? desde, DateOnly? hasta);

    Task<Paginado<MovimientoHistorialItem>> HistorialAsync(
        int? idIngrediente, Models.TipoMovimiento? tipo, DateOnly? desde, DateOnly? hasta, int pagina);

    /// <summary>Ingredientes de un depósito para hacer el conteo físico.</summary>
    Task<InventarioViewModel> ObtenerInventarioAsync(Models.Deposito deposito);

    /// <summary>
    /// Compara el conteo con el stock actual sin guardar nada. Devuelve solo lo contado (lo que
    /// vino en blanco o en negativo no entra), con el stock de este momento.
    /// </summary>
    Task<InventarioViewModel> RevisarInventarioAsync(Models.Deposito deposito, List<InventarioItem> conteo);

    /// <summary>
    /// Aplica el conteo: cada cantidad distinta a la del sistema genera un ajuste.
    /// Las que vienen en blanco no se tocan.
    /// </summary>
    /// <returns>
    /// Cuántos ingredientes se ajustaron, o null si no se guardó nada porque el stock
    /// siguió cambiando mientras se intentaba guardar.
    /// </returns>
    Task<int?> GuardarInventarioAsync(
        Models.Deposito deposito, List<InventarioItem> conteo, string usuarioId);
}
