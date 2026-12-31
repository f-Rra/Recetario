using System.Globalization;
using RecetarioMVC.Models;

namespace RecetarioMVC.Helpers;

/// <summary>El proveedor de un ingreso como se lo llama en la cocina.</summary>
public static class NombreProveedor
{
    public static string De(Proveedor proveedor) => proveedor switch
    {
        Proveedor.Verduleria => "Verdulería",
        Proveedor.Secos => "Secos",
        Proveedor.Carnes => "Carnes",
        _ => "Congelados"
    };

    /// <summary>
    /// Dónde se guarda lo de cada proveedor: verdulería y carnes en la cámara, secos y
    /// congelados en la bodega.
    /// </summary>
    public static Deposito DepositoDe(Proveedor proveedor) =>
        proveedor is Proveedor.Verduleria or Proveedor.Carnes ? Deposito.Camara : Deposito.Bodega;

    /// <summary>
    /// Los días fijos de entrega: verdulería lunes y miércoles, secos martes y jueves. Carnes y
    /// congelados no tienen día fijo.
    /// </summary>
    public static IReadOnlyList<DayOfWeek> Dias(Proveedor proveedor) => proveedor switch
    {
        Proveedor.Verduleria => [DayOfWeek.Monday, DayOfWeek.Wednesday],
        Proveedor.Secos => [DayOfWeek.Tuesday, DayOfWeek.Thursday],
        _ => []
    };

    /// <summary>El que suele llegar ese día; el resto de los días no se sugiere ninguno.</summary>
    public static Proveedor? DelDia(DateOnly fecha) =>
        Enum.GetValues<Proveedor>().Cast<Proveedor?>().FirstOrDefault(r => Dias(r!.Value).Contains(fecha.DayOfWeek));

    /// <summary>La primera entrega habitual del proveedor desde ese día inclusive; null si no tiene día fijo.</summary>
    public static DateOnly? ProximaEntrega(Proveedor proveedor, DateOnly desde)
    {
        if (Dias(proveedor).Count == 0)
            return null;

        return Enumerable.Range(0, 7).Select(desde.AddDays).First(d => Dias(proveedor).Contains(d.DayOfWeek));
    }

    /// <summary>Dónde se guarda y cuándo suele llegar: "Cámara · lunes y miércoles".</summary>
    public static string Detalle(Proveedor proveedor)
    {
        var lugar = DepositoDe(proveedor) == Deposito.Camara ? "Cámara" : "Bodega";
        var dias = Dias(proveedor).Select(d => CultureInfo.GetCultureInfo("es-AR").DateTimeFormat.GetDayName(d)).ToList();
        return dias.Count == 0 ? $"{lugar} · sin día fijo" : $"{lugar} · {string.Join(" y ", dias)}";
    }
}
