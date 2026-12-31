namespace RecetarioMVC.ViewModels;

/// <summary>Lo que va a faltar en una semana si se cocina el menú cargado.</summary>
public class FaltantesSemanaViewModel
{
    public DateOnly Lunes { get; set; }

    public List<FaltanteDeSemana> Faltantes { get; set; } = new();

    /// <summary>Cuántos platos del menú se tuvieron en cuenta.</summary>
    public int Platos { get; set; }

    /// <summary>Los platos que usan algo que para su día ya no alcanza.</summary>
    public HashSet<(DateOnly Fecha, int IdReceta)> Afectados { get; set; } = new();

    /// <summary>Los que no entraron en la cuenta porque no se sabe cuántas porciones son.</summary>
    public List<PlatoSinCantidad> SinCantidad { get; set; } = new();
}

public class FaltanteDeSemana
{
    public string Ingrediente { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;

    /// <summary>Lo que falta en el peor momento de la semana.</summary>
    public decimal Falta { get; set; }

    /// <summary>El primer día en que no alcanza.</summary>
    public DateOnly Desde { get; set; }

    /// <summary>El primer ingreso cargado a partir de ese día que trae el ingrediente, si hay.</summary>
    public IngresoQueLoCubre? Ingreso { get; set; }

    /// <summary>
    /// Cuando no hay ingreso cargado: la próxima entrega habitual de su proveedor, desde ese día. Null si
    /// el ingrediente no tiene proveedor o el proveedor no tiene día fijo.
    /// </summary>
    public EntregaHabitual? Habitual { get; set; }
}

public record IngresoQueLoCubre(DateOnly Fecha, decimal Cantidad);
public record PlatoSinCantidad(DateOnly Fecha, string Receta);
public record EntregaHabitual(Models.Proveedor Proveedor, DateOnly Fecha);
