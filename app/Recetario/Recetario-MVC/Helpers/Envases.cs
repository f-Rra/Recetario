namespace RecetarioMVC.Helpers;

/// <summary>
/// Los envases cerrados no se abren para entregar: un pan rallado de 5 kg que pide 1,5 kg sale
/// entero. Esto lleva lo pedido al envase entero más cercano hacia arriba.
/// </summary>
public static class Envases
{
    /// <summary>Lo pedido en envases enteros; sin envase (o sin cantidad) queda como estaba.</summary>
    public static decimal Entregable(decimal cantidad, decimal? tamanoEnvase)
    {
        if (tamanoEnvase is not > 0 || cantidad <= 0)
            return cantidad;

        return Math.Ceiling(cantidad / tamanoEnvase.Value) * tamanoEnvase.Value;
    }
}
