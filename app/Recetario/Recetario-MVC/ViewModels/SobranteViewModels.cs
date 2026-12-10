using RecetarioMVC.Models;

namespace RecetarioMVC.ViewModels;

public class SobranteItem
{
    public int IdSobrante { get; set; }
    public string Ingrediente { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string Unidad { get; set; } = string.Empty;
    public LugarSobrante Lugar { get; set; }
    public DateTime Fecha { get; set; }
}
