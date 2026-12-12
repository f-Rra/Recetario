using System.Text.Json;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Helpers;

/// <summary>
/// Guarda el pedido en curso en la sesión del servidor. Equivale al carrito
/// en memoria del WinForms: se pierde al cerrar sesión y no toca la base.
/// </summary>
public static class CarritoSesion
{
    private const string Clave = "ComanderaCarrito";
    public static CarritoComanda Obtener(ISession sesion)
    {
        var json = sesion.GetString(Clave);
        if (string.IsNullOrEmpty(json))
            return new CarritoComanda();

        return JsonSerializer.Deserialize<CarritoComanda>(json)
               ?? new CarritoComanda();
    }

    public static void Guardar(ISession sesion, CarritoComanda carrito) =>
        sesion.SetString(Clave, JsonSerializer.Serialize(carrito));

    public static void Vaciar(ISession sesion) =>
        Guardar(sesion, new CarritoComanda());
}
