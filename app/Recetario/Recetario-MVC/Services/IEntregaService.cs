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

    /// <summary>
    /// Entrega la mercadería de una comanda confirmada y descuenta el stock. Si no alcanza el
    /// stock de algún ingrediente no cambia nada y devuelve los faltantes.
    /// </summary>
    Task<ResultadoEntrega> EntregarAsync(int idComanda, string usuarioId);
}
