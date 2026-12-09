using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>Lo que se espera recibir de los proveedores, día por día.</summary>
public interface IIngresoService
{
    /// <summary>Los del último mes y los que vienen, del más nuevo al más viejo.</summary>
    Task<List<IngresoItem>> ListarAsync();

    Task<List<IngredienteParaIngreso>> ListarIngredientesAsync();

    /// <returns>Por qué no se guardó, o null si se guardó.</returns>
    Task<string?> CrearAsync(IngresoFormViewModel modelo, string usuarioId);

    /// <returns>Falso si no existe.</returns>
    Task<bool> EliminarAsync(int idIngreso);
}
