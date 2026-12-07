namespace RecetarioMVC.Models;

public class Receta
{
    public int IdReceta { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int IdClasificacion { get; set; }
    public int PorcionesBase { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Qué parte de los que ingresan suele elegirla (1 a 100). Sirve para sugerir los comensales
    /// de la receta en el menú del día: una parrilla la pide el 40 %, un plato único el 100 %.
    /// Null es "no se sabe": se usan los que ingresaron.
    /// </summary>
    public int? PorcentajeEleccion { get; set; }

    public Clasificacion Clasificacion { get; set; } = null!;
    public ICollection<IngredienteReceta> Ingredientes { get; set; } = new List<IngredienteReceta>();
    public ICollection<Procedimiento> Procedimientos { get; set; } = new List<Procedimiento>();
}
