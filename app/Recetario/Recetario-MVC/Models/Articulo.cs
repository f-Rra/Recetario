namespace RecetarioMVC.Models;

/// <summary>
/// Una marca y presentación de un ingrediente: lo que se compra y se cuenta en el inventario.
/// Las recetas piden el ingrediente, no el artículo.
/// </summary>
public class Articulo
{
    public int IdArticulo { get; set; }
    public int IdIngrediente { get; set; }
    public int IdSubrubro { get; set; }

    /// <summary>El texto con el que figura en Polaris. Sirve para reconocerlo, no se muestra al contar.</summary>
    public string Descripcion { get; set; } = string.Empty;

    public string? Marca { get; set; }

    /// <summary>En qué se cuenta: caja, bolsa, paquete... Null mientras no se sepa.</summary>
    public string? Envase { get; set; }

    /// <summary>Cuántas unidades sueltas trae el envase. Null si se cuenta entero.</summary>
    public int? SueltasPorEnvase { get; set; }

    /// <summary>
    /// Cuánto trae cada suelta, o el envase si no tiene sueltas, en la unidad del ingrediente.
    /// Null mientras no se sepa.
    /// </summary>
    public decimal? Contenido { get; set; }

    /// <summary>Lo que ya no se compra se desactiva, para que no aparezca al contar.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>La posición en la estantería, dentro del subrubro.</summary>
    public int Orden { get; set; }

    public Ingrediente Ingrediente { get; set; } = null!;
    public Subrubro Subrubro { get; set; } = null!;
}
