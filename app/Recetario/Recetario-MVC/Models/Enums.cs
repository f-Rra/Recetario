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
    Eliminacion = 3,
    CambioDeCantidad = 4
}

/// <summary>
/// En qué punto está una comanda. Pendiente: armada con la proyección del día anterior, todavía no
/// toca el stock. Entregada: la bodega entregó la mercadería y recién ahí baja.
/// </summary>
public enum EstadoComanda
{
    // El 1 era el borrador que había que confirmar a la mañana; se conservan los valores guardados
    Pendiente = 2,
    Entregada = 3
}

/// <summary>Las filas de la planilla del menú semanal.</summary>
public enum FilaMenu
{
    Entrada = 1,
    Vegetariano = 2,
    PlatoPrincipal = 3,
    Guarnicion = 4,
    Opcion = 5,
    Salsa = 6,
    Parrilla = 7,
    Ensalada = 8,
    Postre = 9
}

/// <summary>De qué proveedor llega la mercadería; cada uno tiene sus días.</summary>
public enum Proveedor
{
    Verduleria = 1,
    Secos = 2,
    Carnes = 3,
    Congelados = 4
}

/// <summary>Dónde queda en la cocina lo que se entregó de más.</summary>
public enum LugarSobrante
{
    Pasteleria = 1,
    EstanteriaCocina = 2
}

/// <summary>Cómo dejó de estar en la cocina un sobrante.</summary>
public enum CierreSobrante
{
    Usado = 1,
    Descartado = 2
}

/// <summary>
/// Dónde se guarda cada ingrediente: bodega lo seco, cámara lo refrigerado.
/// </summary>
public enum Deposito
{
    Bodega = 1,
    Camara = 2
}
