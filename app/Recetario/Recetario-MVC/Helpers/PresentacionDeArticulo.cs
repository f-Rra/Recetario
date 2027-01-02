namespace RecetarioMVC.Helpers;

public static class PresentacionDeArticulo
{
    public static readonly string[] Envases = ["Bolsa", "Caja", "Pouch", "Balde", "Lata", "Pote", "Botella", "Paquete", "Kilo"];

    /// <summary>"Caja de 4 × 2,82 kg", con lo que se sepa.</summary>
    public static string Texto(string? envase, int? sueltas, decimal? contenido, string unidad)
    {
        if (envase is null)
            return "Sin presentación";
        if (contenido is not { } cuanto)
            return sueltas is { } n ? $"{envase} de {n}" : envase;

        var cada = FormatoCantidad.Formatear(cuanto, unidad);
        return sueltas is { } s ? $"{envase} de {s} × {cada}" : $"{envase} de {cada}";
    }
}
