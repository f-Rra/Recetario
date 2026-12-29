using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IReporteService
{
    /// <summary>El reporte pedido, del mes al que pertenece esa fecha.</summary>
    Task<ReporteViewModel> ObtenerAsync(TipoReporte tipo, DateOnly mes);
}
