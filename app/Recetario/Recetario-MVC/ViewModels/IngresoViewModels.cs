using System.ComponentModel.DataAnnotations;
using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

public class IngresoFormViewModel
{
    [Required(ErrorMessage = "Elegí la fecha.")]
    public DateOnly? Fecha { get; set; }

    [Required(ErrorMessage = "Elegí el proveedor.")]
    public Proveedor? Proveedor { get; set; }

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
    public Proveedor Proveedor { get; set; }
    public DateTime? FechaControl { get; set; }
    public string? ControladoPor { get; set; }
    public List<IngresoItemDetalle> Detalles { get; set; } = new();

    public bool Controlado => FechaControl.HasValue;
    public int Diferencias => Detalles.Count(d => d.Diferencia is not (null or 0));

    /// <summary>
    /// Atrasado es el que ya pasó su día y nadie controló lo que llegó: sale de la fecha,
    /// no se guarda.
    /// </summary>
    public EstadoIngreso EstadoAl(DateOnly hoy) =>
        Controlado ? (Diferencias == 0 ? EstadoIngreso.Completo : EstadoIngreso.ConDiferencias)
        : Fecha < hoy ? EstadoIngreso.Atrasado
        : EstadoIngreso.PorRecibir;
}

public enum EstadoIngreso { PorRecibir, Atrasado, ConDiferencias, Completo }

/// <summary>Una semana de ingresos, de lunes a sábado (con domingo solo si ese día hay uno).</summary>
public class IngresosSemanaViewModel
{
    public DateOnly Lunes { get; set; }
    public DateOnly Hoy { get; set; }
    public List<IngresoItem> Ingresos { get; set; } = new();

    /// <summary>El papel en blanco de la ventana Cargar ingreso, o lo que ya se había escrito si volvió con un error.</summary>
    public IngresoFormViewModel Formulario { get; set; } = new();
    public List<IngredienteParaIngreso> Ingredientes { get; set; } = new();
    public bool AbrirFormulario { get; set; }

    public bool ConDomingo => Ingresos.Any(i => i.Fecha == Lunes.AddDays(6));
    public IReadOnlyList<DateOnly> Dias => Enumerable.Range(0, ConDomingo ? 7 : 6).Select(Lunes.AddDays).ToList();
    public bool EsEstaSemana => Hoy >= Lunes && Hoy <= Lunes.AddDays(6);

    public IEnumerable<IngresoItem> De(DateOnly fecha) => Ingresos.Where(i => i.Fecha == fecha);
    public int Contar(EstadoIngreso estado) => Ingresos.Count(i => i.EstadoAl(Hoy) == estado);
}

public class IngresoItemDetalle
{
    public string Ingrediente { get; set; } = string.Empty;
    public int IdIngresoDetalle { get; set; }
    public int IdIngrediente { get; set; }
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
