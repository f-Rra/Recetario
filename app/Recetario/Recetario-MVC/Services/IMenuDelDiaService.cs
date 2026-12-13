using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public interface IMenuDelDiaService
{
    Task<MenuDelDiaViewModel> ObtenerHoyAsync();
}
