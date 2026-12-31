using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class StockService : IStockService
{
    private const int MovimientosPorPagina = 25;

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public StockService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<string?> RegistrarMovimientoAsync(MovimientoFormViewModel modelo, string usuarioId)
    {
        var cantidad = Math.Round(modelo.Cantidad!.Value, 4);
        var tipo = modelo.Tipo!.Value;

        // Para entrada/salida la cantidad debe ser positiva; el ajuste admite 0
        // ("conté y no queda nada")
        if (cantidad < 0 || (cantidad == 0 && tipo != TipoMovimiento.Ajuste))
            return "La cantidad debe ser mayor a cero.";

        string? error = null;

        try
        {
            // El ingrediente se lee adentro del reintento: si el stock cambia mientras tanto
            // (otra persona cargando un movimiento, o una comanda), se vuelve a leer y el
            // movimiento se aplica sobre el valor nuevo en lugar de pisarlo
            await ReintentoPorConcurrencia.EjecutarAsync(_context, async () =>
            {
                error = null;

                var ingrediente = await _context.Ingredientes.FindAsync(modelo.IdIngrediente);
                if (ingrediente is null)
                {
                    error = "El ingrediente no existe.";
                    return;
                }

                // Una salida no puede llevarse más de lo que hay: el stock quedaría en negativo.
                // Si lo que está mal es el número del sistema, eso se corrige con un ajuste.
                // Se revisa adentro del reintento para comparar contra el stock recién leído
                if (tipo == TipoMovimiento.Salida && cantidad > ingrediente.StockActual)
                {
                    await _context.Entry(ingrediente).Reference(i => i.Unidad).LoadAsync();
                    var unidad = ingrediente.Unidad.Abreviatura;

                    error = $"No se puede sacar {cantidad:0.####} {unidad}: en stock hay {ingrediente.StockActual:0.####} {unidad}. " +
                            "Si la cantidad del sistema está mal, cargá un ajuste con lo que contaste.";
                    return;
                }

                var estrategia = _context.Database.CreateExecutionStrategy();
                await estrategia.ExecuteAsync(async () =>
                {
                    await using var transaccion = await _context.Database.BeginTransactionAsync();

                    _context.MovimientosStock.Add(new MovimientoStock
                    {
                        IdIngrediente = ingrediente.IdIngrediente,
                        Tipo = tipo,
                        Cantidad = cantidad,
                        IdUnidad = ingrediente.IdUnidad,
                        Fecha = _reloj.Ahora(),
                        UsuarioId = usuarioId,
                        Observaciones = string.IsNullOrWhiteSpace(modelo.Observaciones)
                            ? null
                            : modelo.Observaciones.Trim()
                    });

                    // Misma semántica que el trigger viejo
                    ingrediente.StockActual = tipo switch
                    {
                        TipoMovimiento.Entrada => ingrediente.StockActual + cantidad,
                        TipoMovimiento.Salida => ingrediente.StockActual - cantidad,
                        TipoMovimiento.Ajuste => cantidad,
                        _ => ingrediente.StockActual
                    };

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();
                });
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            // Tres intentos seguidos chocaron con otra persona que seguía moviendo el stock
            return "El stock de este ingrediente cambió mientras se registraba el movimiento. Probá de nuevo.";
        }

        return error;
    }

    // Si todavía no se hizo ningún inventario, se mira lo que se movió en este tiempo
    private const int DiasSinInventarioPrevio = 30;

    public async Task<InventarioViewModel> ObtenerInventarioAsync(Deposito deposito)
    {
        var ultimo = await _context.Inventarios
            .Where(i => i.Deposito == deposito)
            .OrderByDescending(i => i.Fecha)
            .Select(i => (DateTime?)i.Fecha)
            .FirstOrDefaultAsync();

        var desde = ultimo ?? _reloj.Ahora().AddDays(-DiasSinInventarioPrevio);

        var ingredientes = await _context.Ingredientes
            .Where(i => i.Deposito == deposito)
            .OrderBy(i => i.Descripcion)
            .Select(i => new InventarioItem
            {
                IdIngrediente = i.IdIngrediente,
                Codigo = i.Codigo,
                Ingrediente = i.Descripcion,
                Unidad = i.Unidad.Abreviatura,
                Proveedor = i.Proveedor,
                StockActual = i.StockActual
            })
            .ToListAsync();

        var ids = ingredientes.Select(i => i.IdIngrediente).ToList();
        var movimientos = await _context.MovimientosStock
            .Where(m => ids.Contains(m.IdIngrediente) && m.Fecha > desde)
            .OrderBy(m => m.Fecha).ThenBy(m => m.IdMovimiento)
            .Select(m => new { m.IdIngrediente, m.Fecha, m.Tipo, m.Cantidad })
            .ToListAsync();

        var porIngrediente = movimientos.ToLookup(m => m.IdIngrediente);
        foreach (var item in ingredientes)
        {
            var suyos = porIngrediente[item.IdIngrediente].ToList();
            item.Entro = suyos.Where(m => m.Tipo == TipoMovimiento.Entrada).Sum(m => m.Cantidad);
            item.Salio = suyos.Where(m => m.Tipo == TipoMovimiento.Salida).Sum(m => m.Cantidad);
            item.Movimientos = suyos
                .Select(m => new MovimientoDelPeriodo { Fecha = m.Fecha, Tipo = m.Tipo, Cantidad = m.Cantidad })
                .ToList();
        }

        return new InventarioViewModel
        {
            Deposito = deposito,
            UltimoInventario = ultimo is null ? null : DateOnly.FromDateTime(ultimo.Value),
            Desde = DateOnly.FromDateTime(desde),
            Ingredientes = ingredientes
        };
    }

    public async Task<InventarioViewModel> RevisarInventarioAsync(Deposito deposito, List<InventarioItem> conteo)
    {
        var contados = Contados(conteo);
        var inventario = await ObtenerInventarioAsync(deposito);

        inventario.Ingredientes = inventario.Ingredientes
            .Where(i => contados.ContainsKey(i.IdIngrediente))
            .ToList();

        foreach (var item in inventario.Ingredientes)
            item.Contado = contados[item.IdIngrediente];

        return inventario;
    }

    // Lo que de verdad se contó, por ingrediente
    private static Dictionary<int, decimal> Contados(List<InventarioItem> conteo) =>
        conteo.Where(c => c.Contado.HasValue && c.Contado.Value >= 0)
              .ToDictionary(c => c.IdIngrediente, c => Math.Round(c.Contado!.Value, 4));

    public async Task<int?> GuardarInventarioAsync(
        Deposito deposito, List<InventarioItem> conteo, string usuarioId)
    {
        var contados = Contados(conteo);

        if (contados.Count == 0)
            return 0;

        var ids = contados.Keys.ToList();
        var momento = _reloj.Ahora();
        var ajustados = 0;

        try
        {
            await AplicarConteoAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Tres intentos seguidos chocaron con alguien que seguía moviendo el stock.
            // La transacción se deshizo: no quedó ningún ajuste a medias
            return null;
        }

        return ajustados;

        // Los ingredientes se leen adentro del reintento: si una comanda cambió el stock de alguno
        // mientras se guardaba el conteo, se vuelve a leer y se compara contra el valor nuevo
        Task AplicarConteoAsync() => ReintentoPorConcurrencia.EjecutarAsync(_context, async () =>
        {
            var ingredientes = await _context.Ingredientes
                .Where(i => i.Deposito == deposito && ids.Contains(i.IdIngrediente))
                .ToListAsync();

            var estrategia = _context.Database.CreateExecutionStrategy();

            await estrategia.ExecuteAsync(async () =>
            {
                await using var transaccion = await _context.Database.BeginTransactionAsync();
                ajustados = 0;
                var detalles = new List<InventarioDetalle>();

                foreach (var ingrediente in ingredientes)
                {
                    var contado = contados[ingrediente.IdIngrediente];

                    // Se anota todo lo contado, coincida o no: con esto se arma el reporte
                    detalles.Add(new InventarioDetalle
                    {
                        IdIngrediente = ingrediente.IdIngrediente,
                        IdUnidad = ingrediente.IdUnidad,
                        Sistema = ingrediente.StockActual,
                        Contado = contado
                    });

                    // Lo que ya coincide con el sistema no genera movimiento
                    if (contado == ingrediente.StockActual)
                        continue;

                    _context.MovimientosStock.Add(new MovimientoStock
                    {
                        IdIngrediente = ingrediente.IdIngrediente,
                        Tipo = TipoMovimiento.Ajuste,
                        Cantidad = contado,
                        IdUnidad = ingrediente.IdUnidad,
                        Fecha = momento,
                        UsuarioId = usuarioId,
                        Observaciones = $"Inventario de {NombreDeposito.De(deposito).ToLowerInvariant()}"
                    });

                    ingrediente.StockActual = contado;
                    ajustados++;
                }

                // Queda constancia aunque todo haya coincidido: desde acá se cuenta lo próximo
                _context.Inventarios.Add(new InventarioRealizado
                {
                    Deposito = deposito,
                    Fecha = momento,
                    UsuarioId = usuarioId,
                    Contados = contados.Count,
                    Ajustados = ajustados,
                    Detalles = detalles
                });

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            });
        });
    }

    public Task<Paginado<MovimientoHistorialItem>> HistorialAsync(
        int? idIngrediente, TipoMovimiento? tipo, DateOnly? desde, DateOnly? hasta, int pagina)
    {
        var query = Filtrados(idIngrediente, desde, hasta);
        if (tipo.HasValue)
            query = query.Where(m => m.Tipo == tipo.Value);

        // El desempate por id hace el orden total: sin él, dos movimientos de
        // la misma hora podrían caer en dos páginas o en ninguna
        var ordenada = query
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.IdMovimiento)
            .Select(m => new MovimientoHistorialItem
            {
                Fecha = m.Fecha,
                Ingrediente = m.Ingrediente.Descripcion,
                Tipo = m.Tipo,
                Cantidad = m.Cantidad,
                Unidad = m.Unidad.Abreviatura,
                Usuario = m.Usuario.Nombre + " " + m.Usuario.Apellido,
                Observaciones = m.Observaciones
            });

        return Paginacion.AplicarAsync(ordenada, pagina, MovimientosPorPagina);
    }

    public async Task<Dictionary<TipoMovimiento, int>> ContarPorTipoAsync(
        int? idIngrediente, DateOnly? desde, DateOnly? hasta) =>
        await Filtrados(idIngrediente, desde, hasta)
            .GroupBy(m => m.Tipo)
            .Select(g => new { Tipo = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Tipo, x => x.Cantidad);

    private IQueryable<MovimientoStock> Filtrados(int? idIngrediente, DateOnly? desde, DateOnly? hasta)
    {
        var query = _context.MovimientosStock.AsQueryable();

        if (idIngrediente.HasValue)
            query = query.Where(m => m.IdIngrediente == idIngrediente.Value);
        if (desde.HasValue)
            query = query.Where(m => m.Fecha >= desde.Value.ToDateTime(TimeOnly.MinValue));
        if (hasta.HasValue)
            query = query.Where(m => m.Fecha < hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        return query;
    }
}
