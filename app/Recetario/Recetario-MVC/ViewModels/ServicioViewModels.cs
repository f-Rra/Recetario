namespace RecetarioMVC.ViewModels;

/// <summary>Lo que se cocinó un día y lo que sobró, para anotarlo al terminar el servicio.</summary>
public class ServicioDiaViewModel
{
    public DateOnly Fecha { get; set; }
    public List<ServicioComandaItem> Comandas { get; set; } = new();

    /// <summary>De lunes a viernes de esa semana, con cuánto va anotado cada día.</summary>
    public List<DiaDeServicio> Semana { get; set; } = new();
}

public record DiaDeServicio(DateOnly Fecha, int Anotados, int Total);

/// <summary>Lo que sobró de un plato otro día que se hizo.</summary>
public record ServicioAnterior(DateOnly Fecha, int Porciones, int Sobrantes);

public class ServicioComandaItem
{
    public int IdComanda { get; set; }
    public int IdReceta { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public int Porciones { get; set; }

    /// <summary>Null mientras no se anotó.</summary>
    public int? Sobrantes { get; set; }

    /// <summary>Las últimas veces que se hizo y se anotó, de la más reciente a la más vieja.</summary>
    public List<ServicioAnterior> Historial { get; set; } = new();

    public int? Servidas => Sobrantes is null ? null : Porciones - Sobrantes;
}
