using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>Lo de administración sobre los ingredientes: rubros, la marca de recetas y los artículos.</summary>
public interface IProductoService
{
    /// <param name="rubro">Null abre el del producto pedido o el primero; 0 son todos.</param>
    Task<ProductosPaginaViewModel> ObtenerPaginaAsync(string? busqueda, int? rubro, int? subrubro, int? id);

    Task<int> CrearAsync(ProductoFormViewModel modelo, string usuarioId);

    /// <returns>null si se guardó; el motivo si no se pudo.</returns>
    Task<string?> EditarAsync(ProductoFormViewModel modelo);

    /// <summary>Con IdArticulo en cero es un artículo nuevo.</summary>
    Task<string?> GuardarArticuloAsync(ArticuloFormViewModel modelo);

    /// <summary>El principal es el que se usa cuando no se elige otro.</summary>
    Task<bool> HacerPrincipalAsync(int idArticulo);
}
