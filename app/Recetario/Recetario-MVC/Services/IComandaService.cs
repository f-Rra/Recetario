using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IComandaService
{

    /// <summary>Le pone a cada receta del carrito lo que se cocinó la última vez, mirado desde esa fecha.</summary>
    Task CompletarPorcionesAsync(CarritoComanda carrito, DateOnly fecha);

    /// <summary>Datos mínimos de la receta para sumarla al carrito. Null si no existe o está inactiva.</summary>
    Task<CarritoItem?> ObtenerParaCarritoAsync(int idReceta);

    /// <summary>
    /// Registra el pedido completo, pendiente de entrega: una comanda por receta con sus
    /// ingredientes y modificaciones, y devuelve el PDF. No toca el stock: baja al entregar.
    /// </summary>
    Task<ResultadoGeneracion> GenerarAsync(CarritoComanda carrito, string usuarioId, bool borrador = false);

    /// <summary>
    /// Vuelve a calcular ingredientes, modificaciones y pasos de una comanda para esas porciones.
    /// </summary>
    Task RehacerAsync(Comanda comanda, int porciones, List<ModificacionCarrito> modificaciones);

    Task<ComandaDetalleViewModel?> ObtenerDetalleAsync(int idComanda);
}
