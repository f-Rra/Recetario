using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

/// <summary>El menú semanal: qué recetas van cada día, en las filas de la planilla.</summary>
public interface IMenuService
{
    /// <summary>La semana que contiene a <paramref name="dia"/>, de lunes a viernes.</summary>
    Task<MenuSemanaViewModel> ObtenerSemanaAsync(DateOnly dia);

    /// <returns>Por qué no se agregó, o null si se agregó.</returns>
    Task<string?> AgregarAsync(DateOnly fecha, Models.FilaMenu fila, int idReceta);

    Task QuitarAsync(int idMenuItem);

    /// <summary>
    /// Copia el menú de una semana a otra, que tiene que estar vacía: los menús se alternan en el
    /// mes, así que se carga una vez y se repite.
    /// </summary>
    /// <returns>Por qué no se copió, o null si se copió.</returns>
    Task<string?> CopiarSemanaAsync(DateOnly semanaOrigen, DateOnly semanaDestino);
}
