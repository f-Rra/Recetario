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

    /// <summary>
    /// Las porciones que sobraron al terminar el servicio, que anota el encargado. Null mientras no
    /// se anotó; 0 es "no sobró nada". Lo servido es lo cocinado menos esto.
    /// </summary>
    public int? PorcionesSobrantes { get; set; }

    /// <summary>
    /// Armada desde el menú pero todavía sin imprimir: la bodega no la ve ni cuenta en el historial.
    /// </summary>
    public bool Borrador { get; set; }

    /// <summary>Se modificó después de imprimirse: hay que volver a entregar la hoja de su sector.</summary>
    public bool Cambiada { get; set; }

    /// <summary>Se sacó del día. La fila se conserva para que no vuelva a armarse sola desde el menú.</summary>
    public bool Quitada { get; set; }

    /// <summary>La sumó la cocina a mano: no depende de que la receta esté en el menú.</summary>
    public bool Agregada { get; set; }

    public Receta Receta { get; set; } = null!;
    public ApplicationUser Usuario { get; set; } = null!;
    public Persona Persona { get; set; } = null!;
    public ICollection<Modificacion> Modificaciones { get; set; } = new List<Modificacion>();

    /// <summary>Lo que se cocinó: los ingredientes con las modificaciones ya aplicadas.</summary>
    public ICollection<IngredienteComanda> Ingredientes { get; set; } = new List<IngredienteComanda>();

    /// <summary>El procedimiento de la receta tal como estaba al generar la comanda.</summary>
    public ICollection<PasoComanda> Pasos { get; set; } = new List<PasoComanda>();
}
