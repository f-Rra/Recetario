using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>Lo que pasó en el servicio: cuánto se cocinó de cada plato y cuánto sobró.</summary>
public interface IServicioService
{
    /// <summary>Las comandas de un día, con lo que sobró de cada una si ya se anotó.</summary>
    Task<ServicioDiaViewModel> ObtenerDiaAsync(DateOnly fecha);

    /// <summary>
    /// Anota las porciones que sobraron, por comanda; vacío deja la comanda como no anotada. Todo o
    /// nada: si una cantidad no vale no se guarda ninguna.
    /// </summary>
    /// <returns>Por qué no se guardó, o null si se guardó.</returns>
    Task<string?> AnotarAsync(DateOnly fecha, IReadOnlyDictionary<int, int?> sobrantes);
}
