using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>Lo que se espera recibir de los proveedores, día por día.</summary>
public interface IIngresoService
{
    /// <summary>Los de esas fechas (ambas incluidas), por día y dentro del día por proveedor.</summary>
    Task<List<IngresoItem>> ListarAsync(DateOnly desde, DateOnly hasta);

    /// <summary>Los que falta controlar, de hoy y de antes: lo que la bodega tiene que recibir.</summary>
    Task<List<IngresoItem>> ListarPorRecibirAsync();

    /// <summary>Los que se controlaron hoy, para que la bodega vea lo que ya recibió.</summary>
    Task<List<IngresoItem>> ListarRecibidosHoyAsync();

    /// <summary>
    /// Registra lo que llegó de cada renglón (por IdIngresoDetalle) y lo suma al stock.
    /// Hay que informar todos; cero es que no vino.
    /// </summary>
    /// <returns>Por qué no se registró, o null si se registró.</returns>
    Task<string?> RecibirAsync(int idIngreso, string usuarioId, IReadOnlyDictionary<int, decimal> recibido);

    Task<List<IngredienteParaIngreso>> ListarIngredientesAsync();

    /// <returns>Por qué no se guardó, o null si se guardó.</returns>
    Task<string?> CrearAsync(IngresoFormViewModel modelo, string usuarioId);

    /// <summary>Solo los que no se controlaron: los otros ya movieron el stock.</summary>
    /// <returns>Por qué no se eliminó, o null si se eliminó.</returns>
    Task<string?> EliminarAsync(int idIngreso);
}
