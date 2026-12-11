namespace RecetarioMVC.Models;

/// <summary>Una receta del menú de un día, en la fila de la planilla donde va.</summary>
public class MenuItem
{
    public int IdMenuItem { get; set; }
    public DateOnly Fecha { get; set; }
    public FilaMenu Fila { get; set; }
    public int IdReceta { get; set; }

    public Receta Receta { get; set; } = null!;
}
