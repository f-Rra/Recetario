using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

public class ComandaListaItem
{
    public int IdComanda { get; set; }
    public DateOnly Fecha { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;
    public int Porciones { get; set; }
    public string Responsable { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public int CantidadModificaciones { get; set; }
    public EstadoComanda Estado { get; set; }

    /// <summary>Cuando hay una sola modificación, la columna muestra su texto.</summary>
    public ModificacionItem? PrimeraModificacion { get; set; }
}

public class ComandaDetalleViewModel
{
    public int IdComanda { get; set; }
    public DateOnly Fecha { get; set; }
    public int IdReceta { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;
    public int Porciones { get; set; }
    public int PorcionesBase { get; set; }
    public string Responsable { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public EstadoComanda Estado { get; set; }

    /// <summary>Lo que se cocinó: los ingredientes guardados al generar la comanda, con las modificaciones aplicadas.</summary>
    public List<IngredienteEscaladoItem> Ingredientes { get; set; } = new();

    public List<PasoItem> Pasos { get; set; } = new();
    public List<ModificacionItem> Modificaciones { get; set; } = new();
}

public class IngredienteEscaladoItem
{
    public int IdIngrediente { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;

    /// <summary>La fila de la comanda (solo en el detalle): sobre ella se registra lo entregado.</summary>
    public int IdIngredienteComanda { get; set; }

    /// <summary>Lo que se entregó de verdad; nulo mientras la comanda no se entregó.</summary>
    public decimal? CantidadEntregada { get; set; }

    /// <summary>Tamaño del envase cerrado del ingrediente, si lo tiene.</summary>
    public decimal? TamanoEnvase { get; set; }

    /// <summary>Lo que se propone entregar: lo pedido llevado a envases enteros, si los hay.</summary>
    public decimal Sugerida => Helpers.Envases.Entregable(Cantidad, TamanoEnvase);

    /// <summary>Entregado menos pedido: positivo es de más (un envase cerrado), negativo de menos.</summary>
    public decimal? Diferencia => CantidadEntregada - Cantidad;
}

public class ModificacionItem
{
    public TipoModificacion Tipo { get; set; }
    public string? IngredienteOriginal { get; set; }
    public string? IngredienteReemplazo { get; set; }
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;

    public string Descripcion => Tipo switch
    {
        TipoModificacion.Sustitucion =>
            $"Sustituir {IngredienteOriginal} por {IngredienteReemplazo} ({Medida})",
        TipoModificacion.Adicion =>
            $"Agregar {IngredienteReemplazo} ({Medida})",
        TipoModificacion.CambioDeCantidad =>
            $"Cambiar la cantidad de {IngredienteOriginal} a {Medida}",
        _ =>
            $"Quitar {IngredienteOriginal} ({Medida})"
    };

    /// <summary>Versión corta para la columna del historial.</summary>
    public string Resumen => Tipo switch
    {
        TipoModificacion.Sustitucion => $"{IngredienteOriginal} → {IngredienteReemplazo}",
        TipoModificacion.Adicion => $"Agregar {IngredienteReemplazo}",
        TipoModificacion.CambioDeCantidad => $"{IngredienteOriginal}: {Medida}",
        _ => $"Quitar {IngredienteOriginal}"
    };

    private string Medida => Helpers.FormatoCantidad.Formatear(Cantidad, Unidad);
}
