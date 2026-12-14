namespace RecetarioMVC.Helpers;

/// <summary>Los sectores que arman las ensaladas y los postres, que además tienen recetas fijas.</summary>
public static class SectoresDelMenu
{
    public static readonly string[] Ensaladas = ["Ensalada"];
    public static readonly string[] Postres = ["Postre", "Decoración"];
    public static readonly string[] ConFijas = [.. Ensaladas, .. Postres];
}
