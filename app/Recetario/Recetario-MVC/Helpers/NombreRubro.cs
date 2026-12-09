using RecetarioMVC.Models;

namespace RecetarioMVC.Helpers;

/// <summary>El rubro de un ingreso como se lo llama en la cocina.</summary>
public static class NombreRubro
{
    public static string De(Rubro rubro) => rubro switch
    {
        Rubro.Verduleria => "Verdulería",
        Rubro.Secos => "Secos",
        Rubro.Carnes => "Carnes",
        _ => "Congelados"
    };

    /// <summary>
    /// El que suele llegar ese día: verdulería lunes y miércoles, secos martes y jueves. Carnes y
    /// congelados no tienen día fijo, así que el resto de los días no se sugiere ninguno.
    /// </summary>
    public static Rubro? DelDia(DateOnly fecha) => fecha.DayOfWeek switch
    {
        DayOfWeek.Monday or DayOfWeek.Wednesday => Rubro.Verduleria,
        DayOfWeek.Tuesday or DayOfWeek.Thursday => Rubro.Secos,
        _ => null
    };
}
