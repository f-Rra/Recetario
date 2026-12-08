using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class EntregaService : IEntregaService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public EntregaService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<ResultadoEntrega> ConfirmarAsync(int idComanda, int? comensales)
    {
        if (comensales is <= 0)
            return ResultadoEntrega.Fallo("Los comensales deben ser mayores a cero.");

        var comanda = await _context.Comandas
            .Include(c => c.Ingredientes).ThenInclude(i => i.Unidad)
            .Include(c => c.Modificaciones).ThenInclude(m => m.Unidad)
            .FirstOrDefaultAsync(c => c.IdComanda == idComanda);

        if (comanda is null)
            return ResultadoEntrega.Fallo("La comanda no existe.");

        if (comanda.Estado != EstadoComanda.Borrador)
            return ResultadoEntrega.Fallo("Solo se puede confirmar una comanda que está en borrador.");

        if (comensales is int reales && reales != comanda.Porciones)
            Reescalar(comanda, reales);

        comanda.Estado = EstadoComanda.Confirmada;
        // Se cocina hoy, no el día en que se armó el borrador
        comanda.Fecha = _reloj.Hoy();
        await _context.SaveChangesAsync();
        return new ResultadoEntrega();
    }

    // Se parte de las cantidades ya redondeadas de la comanda, no de la receta (que puede haber
    // cambiado y de la que se perdió qué ingrediente era cuál si hubo sustituciones): la diferencia
    // contra rehacer la cuenta es de un redondeo, no de una medida
    private static void Reescalar(Comanda comanda, int comensales)
    {
        var factor = comensales / (decimal)comanda.Porciones;

        foreach (var ingrediente in comanda.Ingredientes)
            ingrediente.Cantidad = RedondeoCocina.Redondear(ingrediente.Cantidad * factor, ingrediente.Unidad.Abreviatura);

        foreach (var modificacion in comanda.Modificaciones.Where(m => m.Cantidad > 0))
            modificacion.Cantidad = RedondeoCocina.Redondear(modificacion.Cantidad * factor, modificacion.Unidad.Abreviatura);

        comanda.Porciones = comensales;
    }

    public async Task<BodegaViewModel> ObtenerPendientesAsync()
    {
        var hoy = _reloj.Hoy();

        var pendientes = await _context.Comandas
            .Where(c => c.Estado == EstadoComanda.Confirmada)
            .OrderBy(c => c.Fecha).ThenBy(c => c.IdComanda)
            .Select(c => new ComandaPorEntregar
            {
                IdComanda = c.IdComanda,
                Receta = c.Receta.Nombre,
                Sector = c.Receta.Clasificacion.Nombre,
                Porciones = c.Porciones,
                Ingredientes = c.Ingredientes
                    .OrderBy(i => i.Ingrediente.Deposito).ThenBy(i => i.Ingrediente.Descripcion)
                    .Select(i => new IngredientePorEntregar
                    {
                        IdIngredienteComanda = i.IdIngredienteComanda,
                        Ingrediente = i.Ingrediente.Descripcion,
                        Cantidad = i.Cantidad,
                        Unidad = i.Unidad.Abreviatura,
                        Deposito = i.Ingrediente.Deposito,
                        Stock = i.Ingrediente.StockActual,
                        TamanoEnvase = i.Ingrediente.TamanoEnvase
                    }).ToList()
            })
            .ToListAsync();

        var entregadasHoy = await _context.Comandas
            .CountAsync(c => c.Estado == EstadoComanda.Entregada && c.Fecha == hoy);

        return new BodegaViewModel { Pendientes = pendientes, EntregadasHoy = entregadasHoy };
    }

    public async Task<ResultadoEntrega> EntregarAsync(
        int idComanda, string usuarioId, IReadOnlyDictionary<int, decimal>? entregado = null)
    {
        var resultado = new ResultadoEntrega();

        try
        {
            await ReintentoPorConcurrencia.EjecutarAsync(_context, () =>
                EntregarEnTransaccionAsync(idComanda, usuarioId, entregado, resultado));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Tres intentos seguidos chocaron con otra persona que seguía moviendo el stock
            return ResultadoEntrega.Fallo("El stock cambió mientras se entregaba. Probá de nuevo.");
        }

        return resultado;
    }

    /// <summary>
    /// Un intento de entregar. Lee el stock acá adentro, ya dentro de la transacción, y lo valida
    /// con las mismas entidades que después descuenta: si otra persona lo cambia entre la lectura y
    /// el guardado, EF lo detecta (StockActual tiene token de concurrencia), la transacción se
    /// deshace y ReintentoPorConcurrencia vuelve a llamar acá, con el stock actualizado.
    /// </summary>
    private async Task EntregarEnTransaccionAsync(
        int idComanda, string usuarioId, IReadOnlyDictionary<int, decimal>? entregado, ResultadoEntrega resultado)
    {
        var estrategia = _context.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            // Cada vuelta arranca limpia: lo que dejó un intento anterior no sirve
            resultado.Error = null;
            resultado.Faltantes = new List<FaltanteStock>();

            await using var transaccion = await _context.Database.BeginTransactionAsync();

            var comanda = await _context.Comandas
                .Include(c => c.Ingredientes).ThenInclude(i => i.Ingrediente).ThenInclude(i => i.Unidad)
                .FirstOrDefaultAsync(c => c.IdComanda == idComanda);

            if (comanda is null)
            {
                resultado.Error = "La comanda no existe.";
                return;
            }

            if (comanda.Estado != EstadoComanda.Confirmada)
            {
                resultado.Error = comanda.Estado == EstadoComanda.Entregada
                    ? "Esta comanda ya se entregó."
                    : "Primero hay que confirmar la comanda.";
                return;
            }

            // Lo que se entregó de cada fila: lo que informó la bodega o, si no informó, lo pedido
            var porFila = new Dictionary<int, decimal>();
            foreach (var ingredienteComanda in comanda.Ingredientes)
            {
                var cantidad = entregado is not null && entregado.TryGetValue(ingredienteComanda.IdIngredienteComanda, out var informada)
                    ? informada
                    : ingredienteComanda.Cantidad;

                if (cantidad < 0)
                {
                    resultado.Error = $"La cantidad entregada de {ingredienteComanda.Ingrediente.Descripcion} no puede ser negativa.";
                    return;
                }

                porFila[ingredienteComanda.IdIngredienteComanda] = cantidad;
            }

            if (entregado is not null && entregado.Keys.Any(id => !porFila.ContainsKey(id)))
            {
                resultado.Error = "Hay ingredientes que no pertenecen a esta comanda.";
                return;
            }

            // Lo que sale del stock, sumado por ingrediente: dos filas del mismo ingrediente en la
            // misma comanda (una sustitución que cae sobre otro de la receta) se controlan juntas
            var requerido = comanda.Ingredientes
                .GroupBy(i => i.IdIngrediente)
                .ToDictionary(g => g.Key, g => g.Sum(i => porFila[i.IdIngredienteComanda]));

            var faltantes = new List<FaltanteStock>();
            foreach (var (idIngrediente, cantidad) in requerido)
            {
                var ingrediente = comanda.Ingredientes.First(i => i.IdIngrediente == idIngrediente).Ingrediente;
                if (ingrediente.StockActual < cantidad)
                {
                    faltantes.Add(new FaltanteStock
                    {
                        IdIngrediente = idIngrediente,
                        Ingrediente = ingrediente.Descripcion,
                        Necesario = cantidad,
                        Disponible = ingrediente.StockActual,
                        Unidad = ingrediente.Unidad.Abreviatura
                    });
                }
            }

            if (faltantes.Count > 0)
            {
                // Todavía no se escribió nada: al salir sin Commit la transacción se deshace
                resultado.Faltantes = faltantes.OrderBy(f => f.Ingrediente).ToList();
                return;
            }

            foreach (var ingredienteComanda in comanda.Ingredientes)
            {
                var cantidad = porFila[ingredienteComanda.IdIngredienteComanda];
                ingredienteComanda.CantidadEntregada = cantidad;

                // Algo entregado en cero no se mueve: el movimiento exige una cantidad mayor a cero
                if (cantidad == 0)
                    continue;

                _context.MovimientosStock.Add(new MovimientoStock
                {
                    IdIngrediente = ingredienteComanda.IdIngrediente,
                    Tipo = TipoMovimiento.Salida,
                    Cantidad = cantidad,
                    IdUnidad = ingredienteComanda.IdUnidad,
                    Fecha = _reloj.Ahora(),
                    UsuarioId = usuarioId,
                    Observaciones = $"Entrega comanda #{comanda.IdComanda}"
                });

                // La misma entidad que se validó arriba: si el stock cambió desde que se leyó,
                // este guardado falla en lugar de pisar el cambio
                ingredienteComanda.Ingrediente.StockActual -= cantidad;
            }

            // Primero el stock, que es lo que puede chocar con otra persona; recién después el estado.
            // En SQL Server es una sola transacción y da igual el orden; la base en memoria de los
            // tests no tiene transacciones, y así un choque no deja la comanda entregada a medias
            await _context.SaveChangesAsync();

            comanda.Estado = EstadoComanda.Entregada;
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();
        });
    }
}
