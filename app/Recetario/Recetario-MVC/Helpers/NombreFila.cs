using RecetarioMVC.Models;

namespace RecetarioMVC.Helpers;

/// <summary>Las filas del menú como figuran en la planilla de la cocina.</summary>
public static class NombreFila
{
    public static string De(FilaMenu fila) => fila switch
    {
        FilaMenu.Entrada => "Entrada",
        FilaMenu.Vegetariano => "Menú vegetariano",
        FilaMenu.PlatoPrincipal => "Plato principal",
        FilaMenu.Guarnicion => "Guarnición",
        FilaMenu.Opcion => "Opción",
        FilaMenu.Salsa => "Salsa",
        FilaMenu.Parrilla => "Parrilla",
        FilaMenu.Ensalada => "Ensalada",
        _ => "Postre"
    };
}
