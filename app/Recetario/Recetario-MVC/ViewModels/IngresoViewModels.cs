using System.ComponentModel.DataAnnotations;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

public class IngresoFormViewModel
{
    [Required(ErrorMessage = "Elegí la fecha.")]
    public DateOnly? Fecha { get; set; }

    [Required(ErrorMessage = "Elegí el rubro.")]
    public Rubro? Rubro { get; set; }

    /// <summary>Como en el papel: un renglón por ingrediente. Los que quedan en blanco no cuentan.</summary>
    public List<IngresoRenglon> Renglones { get; set; } = new();
}

public class IngresoRenglon
{
    public int? IdIngrediente { get; set; }

    /// <summary>En la unidad del ingrediente.</summary>
    public decimal? Cantidad { get; set; }
}

public class IngresoItem
{
    public int IdIngreso { get; set; }
    public DateOnly Fecha { get; set; }
    public Rubro Rubro { get; set; }
    public DateTime? FechaControl { get; set; }
    public string? ControladoPor { get; set; }
    public List<IngresoItemDetalle> Detalles { get; set; } = new();

    public bool Controlado => FechaControl.HasValue;
    public int Diferencias => Detalles.Count(d => d.Diferencia is not (null or 0));
}

public class IngresoItemDetalle
{
    public string Ingrediente { get; set; } = string.Empty;
    public int IdIngresoDetalle { get; set; }
    public decimal CantidadEsperada { get; set; }
    public decimal? CantidadRecibida { get; set; }
    public string Unidad { get; set; } = string.Empty;

    /// <summary>Positivo si llegó de más, negativo si faltó; null mientras no se controló.</summary>
    public decimal? Diferencia => CantidadRecibida - CantidadEsperada;
}

public class IngredienteParaIngreso
{
    public int IdIngrediente { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
}
