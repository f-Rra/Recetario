using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IFaltantesService
{
    /// <summary>
    /// Cruza el menú de la semana con el stock y con lo que se espera recibir, día por día, para
    /// avisar qué ingrediente se acaba y desde cuándo. <paramref name="comensales"/> es la
    /// proyección de cada día; cada receta toma su parte según su porcentaje de elección.
    /// </summary>
    Task<FaltantesSemanaViewModel> CalcularAsync(DateOnly semana, int comensales);
}
