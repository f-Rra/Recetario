namespace RecetarioMVC.Models;

/// <summary>
/// Reemplaza a la tabla TiposMovimiento del schema viejo: los valores son fijos
/// porque la lógica de stock depende de ellos (entrada suma, salida resta).
/// </summary>
public enum TipoMovimiento
{
    Entrada = 1,
    Salida = 2,
    Ajuste = 3
}

/// <summary>
/// Reemplaza a la tabla TiposModificacion del schema viejo.
/// </summary>
public enum TipoModificacion
{
    Sustitucion = 1,
    Adicion = 2,
    Eliminacion = 3
}

/// <summary>
/// En qué punto está una comanda. Borrador: la armó cocina la tarde anterior y no toca el stock.
/// Confirmada: a la mañana, con los comensales reales. Entregada: la bodega entregó la mercadería
/// y recién ahí baja el stock.
/// </summary>
public enum EstadoComanda
{
    Borrador = 1,
    Confirmada = 2,
    Entregada = 3
}

/// <summary>
/// Dónde se guarda cada ingrediente: bodega lo seco, cámara lo refrigerado.
/// </summary>
public enum Deposito
{
    Bodega = 1,
    Camara = 2
}
