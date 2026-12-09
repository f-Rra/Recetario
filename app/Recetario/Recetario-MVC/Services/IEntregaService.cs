using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>
/// El camino de una comanda después de generarla: queda pendiente hasta que la bodega la entrega,
/// que es cuando baja el stock, o se anula antes de eso.
/// </summary>
public interface IEntregaService
{
    /// <summary>
    /// Anula una comanda que todavía no se entregó (se armó mal y se vuelve a hacer). No toca el
    /// stock, porque nunca bajó.
    /// </summary>
    Task<ResultadoEntrega> AnularAsync(int idComanda);

    /// <summary>Lo que la bodega tiene que entregar: las comandas pendientes y cuántas de hoy en adelante ya se entregaron.</summary>
    Task<BodegaViewModel> ObtenerPendientesAsync();

    /// <summary>
    /// Registra la entrega de una comanda pendiente y descuenta el stock por lo que se entregó de
    /// verdad. <paramref name="entregado"/> trae la cantidad de cada ingrediente de la comanda
    /// (por su <c>IdIngredienteComanda</c>); lo que no figure se da por entregado tal como se pidió, y
    /// sin nada se entrega todo lo pedido. Si no alcanza el stock de algún ingrediente no cambia nada
    /// y devuelve los faltantes.
    /// </summary>
    Task<ResultadoEntrega> EntregarAsync(
        int idComanda, string usuarioId, IReadOnlyDictionary<int, decimal>? entregado = null);
}
