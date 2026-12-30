namespace RecetarioMVC.Helpers;

/// <summary>
/// Cómo se nombra y en qué orden va cada sector cuando se listan las recetas
/// agrupadas: del plato de entrada al postre, con el nombre en plural.
/// </summary>
public static class NombresDeSector
{
    private static readonly (string Singular, string Plural)[] Sectores =
    [
        ("Entrada", "Entradas"),
        ("Plato Principal", "Platos principales"),
        ("Guarnición", "Guarniciones"),
        ("Opcional", "Opcionales"),
        ("Parrilla", "Parrilla"),
        ("Ensalada", "Ensaladas"),
        ("Postre", "Postres"),
        ("Decoración", "Decoraciones"),
        ("Salsa", "Salsas")
    ];

    /// <summary>El nombre en plural; un sector que no está en la lista queda como se llama.</summary>
    public static string Plural(string sector)
    {
        var encontrado = Sectores.FirstOrDefault(s =>
            string.Equals(s.Singular, sector, StringComparison.OrdinalIgnoreCase));
        return encontrado.Plural ?? sector;
    }

    /// <summary>Lugar del sector en el listado; los desconocidos van al final.</summary>
    public static int Orden(string sector)
    {
        var lugar = Array.FindIndex(Sectores, s =>
            string.Equals(s.Singular, sector, StringComparison.OrdinalIgnoreCase));
        return lugar < 0 ? int.MaxValue : lugar;
    }

    private static readonly string[] EnComanda =
        ["Entrada", "Plato Principal", "Opcional", "Guarnición", "Parrilla", "Ensalada", "Salsa", "Postre", "Decoración"];

    /// <summary>Lugar del sector en las comandas (en pantalla y en el papel) y en el equipo.</summary>
    public static int OrdenEnComanda(string sector)
    {
        var lugar = Array.FindIndex(EnComanda, s => string.Equals(s, sector, StringComparison.OrdinalIgnoreCase));
        return lugar < 0 ? int.MaxValue : lugar;
    }
}
