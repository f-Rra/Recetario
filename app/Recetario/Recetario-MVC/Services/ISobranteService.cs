using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>Lo que quedó abierto en la cocina. Se anota al entregar de más (ver las entregas).</summary>
public interface ISobranteService
{
    /// <summary>Los que siguen en la cocina, por lugar y del más viejo al más nuevo.</summary>
    Task<List<SobranteItem>> ListarAsync();

    /// <summary>Saca un sobrante de la cocina porque se usó o se tiró. No toca el stock.</summary>
    /// <returns>Por qué no se cerró, o null si se cerró.</returns>
    Task<string?> CerrarAsync(int idSobrante, CierreSobrante cierre, string usuarioId);
}
