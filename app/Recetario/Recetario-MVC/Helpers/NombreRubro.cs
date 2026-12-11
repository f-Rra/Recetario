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
    /// Los días fijos de entrega: verdulería lunes y miércoles, secos martes y jueves. Carnes y
    /// congelados no tienen día fijo.
    /// </summary>
    public static IReadOnlyList<DayOfWeek> Dias(Rubro rubro) => rubro switch
    {
        Rubro.Verduleria => [DayOfWeek.Monday, DayOfWeek.Wednesday],
        Rubro.Secos => [DayOfWeek.Tuesday, DayOfWeek.Thursday],
        _ => []
    };

    /// <summary>El que suele llegar ese día; el resto de los días no se sugiere ninguno.</summary>
    public static Rubro? DelDia(DateOnly fecha) =>
        Enum.GetValues<Rubro>().Cast<Rubro?>().FirstOrDefault(r => Dias(r!.Value).Contains(fecha.DayOfWeek));

    /// <summary>La primera entrega habitual del rubro desde ese día inclusive; null si no tiene día fijo.</summary>
    public static DateOnly? ProximaEntrega(Rubro rubro, DateOnly desde)
    {
        if (Dias(rubro).Count == 0)
            return null;

        return Enumerable.Range(0, 7).Select(desde.AddDays).First(d => Dias(rubro).Contains(d.DayOfWeek));
    }
}
