using System.ComponentModel.DataAnnotations;

namespace RecetarioMVC.ViewModels;

/// <summary>Un producto es un ingrediente visto por administración: suma dónde se lista y si va a cocina.</summary>
public class ProductoFormViewModel : IngredienteFormViewModel
{
    public int? IdSubrubro { get; set; }
    public bool UsaEnRecetas { get; set; } = true;
}

public class ArticuloFormViewModel
{
    public int IdArticulo { get; set; }
    public int IdIngrediente { get; set; }

    [StringLength(60, ErrorMessage = "La marca admite hasta {1} caracteres.")]
    public string? Marca { get; set; }

    [StringLength(20, ErrorMessage = "El envase admite hasta {1} caracteres.")]
    public string? Envase { get; set; }

    [Range(1, 9999, ErrorMessage = "Las sueltas van de {1} a {2}.")]
    public int? SueltasPorEnvase { get; set; }

    [Range(0.0001, 999999, ErrorMessage = "El contenido tiene que ser mayor a cero.")]
    public decimal? Contenido { get; set; }

    public bool Activo { get; set; } = true;
}

public record SubrubroOpcion(int IdSubrubro, string Nombre, int Productos);

public record RubroOpcion(int IdRubro, string Nombre, int Productos, List<SubrubroOpcion> Subrubros);

public record ProductoListaItem(int IdIngrediente, string Nombre, string Unidad, decimal Stock, bool Falta, string Subrubro);

public record ArticuloFila(
    int IdArticulo, string? Marca, string? Envase, int? SueltasPorEnvase, decimal? Contenido, bool Activo, bool Principal);

public class ProductoDetalleViewModel
{
    public ProductoFormViewModel Datos { get; set; } = new();
    public string Unidad { get; set; } = string.Empty;
    public string? Rubro { get; set; }
    public string? Subrubro { get; set; }
    public int? IdRubro { get; set; }
    public bool Falta { get; set; }
    public int Recetas { get; set; }
    public List<ArticuloFila> Articulos { get; set; } = [];
}

public class ProductosPaginaViewModel
{
    /// <summary>Los que todavía no tienen subrubro se listan aparte, con este número.</summary>
    public const int SinRubro = -1;

    public string? Busqueda { get; set; }
    public int Rubro { get; set; }
    public int? Subrubro { get; set; }
    public int Total { get; set; }
    public int TotalSinRubro { get; set; }
    public List<RubroOpcion> Rubros { get; set; } = [];
    public List<ProductoListaItem> Lista { get; set; } = [];
    public ProductoDetalleViewModel? Seleccionado { get; set; }
    public ProductoFormViewModel Nuevo { get; set; } = new();
}
