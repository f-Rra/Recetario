namespace RecetarioMVC.ViewModels;

/// <summary>Lo que se cocinó un día y lo que sobró, para anotarlo al terminar el servicio.</summary>
public class ServicioDiaViewModel
{
    public DateOnly Fecha { get; set; }
    public List<ServicioComandaItem> Comandas { get; set; } = new();
}

public class ServicioComandaItem
{
    public int IdComanda { get; set; }
    public string Receta { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public int Porciones { get; set; }

    /// <summary>Null mientras no se anotó.</summary>
    public int? Sobrantes { get; set; }

    public int? Servidas => Sobrantes is null ? null : Porciones - Sobrantes;
}
