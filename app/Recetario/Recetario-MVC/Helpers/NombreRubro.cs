using System.Globalization;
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
    /// Dónde se guarda lo de cada rubro: verdulería y carnes en la cámara, secos y
    /// congelados en la bodega.
    /// </summary>
    public static Deposito DepositoDe(Rubro rubro) =>
        rubro is Rubro.Verduleria or Rubro.Carnes ? Deposito.Camara : Deposito.Bodega;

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

    /// <summary>Dónde se guarda y cuándo suele llegar: "Cámara · lunes y miércoles".</summary>
    public static string Detalle(Rubro rubro)
    {
        var lugar = DepositoDe(rubro) == Deposito.Camara ? "Cámara" : "Bodega";
        var dias = Dias(rubro).Select(d => CultureInfo.GetCultureInfo("es-AR").DateTimeFormat.GetDayName(d)).ToList();
        return dias.Count == 0 ? $"{lugar} · sin día fijo" : $"{lugar} · {string.Join(" y ", dias)}";
    }
}
