namespace RecetarioMVC.Services.Catalogo;

/// <summary>Una fila del catálogo tal como viene escrita. Numero es el renglón del archivo.</summary>
public record FilaCatalogo(
    int Numero, string Rubro, string Subrubro, string Ingrediente, string Polaris, string Detalle,
    string Marca, string SeCompra, string Envase, string Sueltas, string Contenido, string Medida);

public class ResumenImportacion
{
    public int RubrosNuevos { get; set; }
    public int SubrubrosNuevos { get; set; }
    public int IngredientesNuevos { get; set; }
    public int ArticulosNuevos { get; set; }
    public int ArticulosActualizados { get; set; }
    public List<string> Avisos { get; } = [];
}
