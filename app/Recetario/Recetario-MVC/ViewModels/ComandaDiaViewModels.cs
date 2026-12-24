namespace RecetarioMVC.ViewModels;

/// <summary>Cómo está una receta, un sector o un día respecto de la impresión y la entrega.</summary>
public enum EstadoImpresion
{
    SinNada,
    SinImprimir,
    Impresa,
    Cambio,
    Entregada
}

/// <summary>La pantalla de Comandas: un día, armado desde el menú.</summary>
public class ComandaDiaViewModel
{
    public DateOnly Fecha { get; set; }
    public DateOnly Hoy { get; set; }

    /// <summary>De hoy en adelante se puede tocar; lo anterior ya se cocinó.</summary>
    public bool Editable => Fecha >= Hoy;

    public EstadoImpresion Estado { get; set; }
    public bool Impresa { get; set; }
    public List<DiaDeLaSemana> Semana { get; set; } = new();
    public List<SectorDeComanda> Sectores { get; set; } = new();
    public List<string> SectoresCambiados { get; set; } = new();
    public List<string> Faltantes { get; set; } = new();
    public List<OpcionIdNombre> Personas { get; set; } = new();
    public List<IngredienteOpcion> Ingredientes { get; set; } = new();

    public bool TieneRecetas => Sectores.Any(s => s.Recetas.Count > 0);
}

public record DiaDeLaSemana(DateOnly Fecha, EstadoImpresion Estado);
public record OpcionIdNombre(int Id, string Nombre);
public record IngredienteOpcion(int Id, string Nombre, string Unidad);

public class SectorDeComanda
{
    public int IdClasificacion { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public EstadoImpresion Estado { get; set; }
    public List<RecetaDelDia> Recetas { get; set; } = new();

    /// <summary>Las recetas del sector que todavía no están en el día, para agregar o cambiar.</summary>
    public List<OpcionIdNombre> Otras { get; set; } = new();
}

public class RecetaDelDia
{
    public int IdComanda { get; set; }
    public int IdReceta { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Fija { get; set; }
    public int Porciones { get; set; }
    public int IdPersona { get; set; }
    public string Responsable { get; set; } = string.Empty;
    public bool Entregada { get; set; }
    public List<LineaDeComanda> Lineas { get; set; } = new();
}

public class LineaDeComanda
{
    /// <summary>El ingrediente de la receta del que salió esta línea; null si se agregó.</summary>
    public int? IdOriginal { get; set; }
    public int IdIngrediente { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }

    /// <summary>Lo que hay en stock, solo si no alcanza para el día.</summary>
    public string? Hay { get; set; }
}

/// <summary>Una línea tal como la manda la ventana de modificar.</summary>
public class LineaForm
{
    public int? IdOriginal { get; set; }
    public int IdIngrediente { get; set; }
    public decimal Cantidad { get; set; }
}

/// <summary>Las hojas para imprimir, o por qué no se pudo.</summary>
public record Impresion(byte[]? Pdf, string? Error);
