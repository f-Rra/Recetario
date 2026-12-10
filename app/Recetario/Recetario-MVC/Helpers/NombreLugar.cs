using RecetarioMVC.Models;

namespace RecetarioMVC.Helpers;

/// <summary>Dónde queda un sobrante, como se lo dice en la cocina.</summary>
public static class NombreLugar
{
    public static string De(LugarSobrante lugar) => lugar switch
    {
        LugarSobrante.Pasteleria => "pastelería",
        _ => "la estantería de cocina"
    };
}
