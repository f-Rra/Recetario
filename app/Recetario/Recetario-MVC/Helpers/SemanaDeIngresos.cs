using System.Globalization;

namespace RecetarioMVC.Helpers;

/// <summary>Las cuentas de fechas de la pantalla de Ingresos: la semana arranca el lunes.</summary>
public static class SemanaDeIngresos
{
    private static readonly CultureInfo Cultura = new("es-AR");

    // Para no salirse del rango de fechas con un valor escrito a mano en la dirección
    private static readonly DateOnly Primera = new(2000, 1, 1);
    private static readonly DateOnly Ultima = new(2100, 12, 31);

    /// <summary>El lunes de la semana de esa fecha. Una fecha fuera de rango cae en la de hoy.</summary>
    public static DateOnly LunesDe(DateOnly? fecha, DateOnly hoy)
    {
        var f = fecha is { } d && d >= Primera && d <= Ultima ? d : hoy;
        return f.AddDays(-(((int)f.DayOfWeek + 6) % 7));
    }

    /// <summary>"21 al 26 de diciembre", o "28 de diciembre al 2 de enero" si cruza de mes.</summary>
    public static string Rango(DateOnly desde, DateOnly hasta)
    {
        var mes = (DateOnly f) => Cultura.DateTimeFormat.GetMonthName(f.Month);
        return desde.Month == hasta.Month
            ? $"{desde.Day} al {hasta.Day} de {mes(hasta)}"
            : $"{desde.Day} de {mes(desde)} al {hasta.Day} de {mes(hasta)}";
    }

    /// <summary>"LUN", "MIÉ"…</summary>
    public static string DiaCorto(DateOnly fecha) =>
        Cultura.DateTimeFormat.GetAbbreviatedDayName(fecha.DayOfWeek).TrimEnd('.').ToUpperInvariant();

    /// <summary>"Miércoles 23 de diciembre".</summary>
    public static string DiaLargo(DateOnly fecha)
    {
        var dia = Cultura.DateTimeFormat.GetDayName(fecha.DayOfWeek);
        return $"{char.ToUpperInvariant(dia[0])}{dia[1..]} {fecha.Day} de {Cultura.DateTimeFormat.GetMonthName(fecha.Month)}";
    }
}
