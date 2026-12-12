using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IFaltantesService
{
    /// <summary>
    /// Cruza el menú de la semana (de hoy en adelante) con el stock y los ingresos cargados para
    /// avisar qué ingrediente se acaba y desde cuándo. Las porciones de cada plato son las de su
    /// comanda, o si todavía no se armó, las que se cocinaron la última vez en un día parecido.
    /// </summary>
    Task<FaltantesSemanaViewModel> CalcularAsync(DateOnly semana);
}
