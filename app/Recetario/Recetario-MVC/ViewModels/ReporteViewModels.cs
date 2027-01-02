namespace RecetarioMVC.ViewModels;

public enum TipoReporte
{
    Inventarios,
    Ingresos,
    Sobrantes,
    Cambios,
    Consumo
}

/// <summary>Un reporte de un mes, ya armado para mostrar: los cinco comparten la misma tabla.</summary>
public class ReporteViewModel
{
    public TipoReporte Tipo { get; set; }

    /// <summary>Los reportes que puede ver quien está mirando.</summary>
    public TipoReporte[] Disponibles { get; set; } = [];

    /// <summary>El primer día del mes que se muestra.</summary>
    public DateOnly Mes { get; set; }

    public bool HaySiguiente { get; set; }

    public string Cifra { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;

    /// <summary>Los cuatro títulos de la tabla; el último es el de las barras.</summary>
    public string[] Columnas { get; set; } = [];

    public List<FilaReporte> Filas { get; set; } = [];

    /// <summary>Por qué no hay nada para mostrar. Null cuando hay filas.</summary>
    public string? Vacio { get; set; }
}

/// <param name="Barra">Largo de la barra, de 0 a 100.</param>
public record FilaReporte(string Nombre, string Segunda, string Tercera, int Barra, string Valor);
