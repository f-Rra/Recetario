using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>
/// El camino de una comanda después de generarla: de borrador a confirmada (con los comensales
/// reales) y de confirmada a entregada, que es cuando baja el stock.
/// </summary>
public interface IEntregaService
{
    /// <summary>
    /// Confirma un borrador. Si los comensales reales son otros, las cantidades se reescalan.
    /// La comanda pasa a la fecha de hoy, que es cuando se cocina.
    /// </summary>
    Task<ResultadoEntrega> ConfirmarAsync(int idComanda, int? comensales);

    /// <summary>Lo que la bodega tiene que entregar: las comandas confirmadas y cuántas se entregaron hoy.</summary>
    Task<BodegaViewModel> ObtenerPendientesAsync();

    /// <summary>
    /// Registra la entrega de una comanda confirmada y descuenta el stock por lo que se entregó de
    /// verdad. <paramref name="entregado"/> trae la cantidad de cada ingrediente de la comanda
    /// (por su <c>IdIngredienteComanda</c>); lo que no figure se da por entregado tal como se pidió, y
    /// sin nada se entrega todo lo pedido. Si no alcanza el stock de algún ingrediente no cambia nada
    /// y devuelve los faltantes.
    /// </summary>
    Task<ResultadoEntrega> EntregarAsync(
        int idComanda, string usuarioId, IReadOnlyDictionary<int, decimal>? entregado = null);
}
