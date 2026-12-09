namespace RecetarioMVC.Models;

public class Comanda
{
    public int IdComanda { get; set; }
    public int IdReceta { get; set; }
    /// <summary>El día en que se cocina, que no es el día en que se armó.</summary>
    public DateOnly Fecha { get; set; }
    public int Porciones { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public int IdPersona { get; set; }

    /// <summary>Una comanda nueva queda pendiente de entrega; las anteriores a esto quedaron como entregadas.</summary>
    public EstadoComanda Estado { get; set; } = EstadoComanda.Pendiente;

    public Receta Receta { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;
    public Persona Persona { get; set; } = null!;
    public ICollection<Modificacion> Modificaciones { get; set; } = new List<Modificacion>();

    /// <summary>Lo que se cocinó: los ingredientes con las modificaciones ya aplicadas.</summary>
    public ICollection<IngredienteComanda> Ingredientes { get; set; } = new List<IngredienteComanda>();

    /// <summary>El procedimiento de la receta tal como estaba al generar la comanda.</summary>
    public ICollection<PasoComanda> Pasos { get; set; } = new List<PasoComanda>();
}
