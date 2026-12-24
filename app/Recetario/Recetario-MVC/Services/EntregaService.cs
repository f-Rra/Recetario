using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class EntregaService : IEntregaService
{
    private const string SectorDePasteleria = "Postre";

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public EntregaService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<ResultadoEntrega> AnularAsync(int idComanda)
    {
        // Se traen las filas que cuelgan de la comanda para que se borren con ella
        var comanda = await _context.Comandas
            .Include(c => c.Ingredientes)
            .Include(c => c.Modificaciones)
            .Include(c => c.Pasos)
            .FirstOrDefaultAsync(c => c.IdComanda == idComanda);

        if (comanda is null)
            return ResultadoEntrega.Fallo("La comanda no existe.");

        if (comanda.Estado == EstadoComanda.Entregada)
            return ResultadoEntrega.Fallo("Una comanda entregada no se puede anular.");

        _context.Comandas.Remove(comanda);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ResultadoEntrega.Fallo("La comanda cambió mientras se anulaba. Revisala de nuevo.");
        }

        return new ResultadoEntrega();
    }

    /// <summary>
    /// Lo entregado de más queda anotado como sobrante en la cocina. No vuelve al stock: ya salió de
    /// la bodega y el envase está abierto.
    /// </summary>
    private void AnotarSobrantes(Comanda comanda, IReadOnlyDictionary<int, decimal> porFila, string usuarioId)
    {
        // El sector de pastelería guarda lo suyo; el resto va a la estantería de la cocina
        var lugar = comanda.Receta.Clasificacion.Nombre == SectorDePasteleria
            ? LugarSobrante.Pasteleria
            : LugarSobrante.EstanteriaCocina;

        foreach (var filas in comanda.Ingredientes.GroupBy(i => i.IdIngrediente))
        {
            var demas = filas.Sum(i => porFila[i.IdIngredienteComanda] - i.Cantidad);
            if (demas <= 0)
                continue;

            _context.Sobrantes.Add(new Sobrante
            {
                IdIngrediente = filas.Key,
                IdUnidad = filas.First().IdUnidad,
                Cantidad = demas,
                Lugar = lugar,
                IdComanda = comanda.IdComanda,
                UsuarioId = usuarioId,
                Fecha = _reloj.Ahora()
            });
        }
    }

    public async Task<BodegaViewModel> ObtenerPendientesAsync()
    {
        var hoy = _reloj.Hoy();

        var pendientes = await _context.Comandas
            .Where(c => c.Estado == EstadoComanda.Pendiente && !c.Borrador)
            .OrderBy(c => c.Fecha).ThenBy(c => c.IdComanda)
            .Select(c => new ComandaPorEntregar
            {
                IdComanda = c.IdComanda,
                Receta = c.Receta.Nombre,
                Sector = c.Receta.Clasificacion.Nombre,
                Porciones = c.Porciones,
                Fecha = c.Fecha,
                Ingredientes = c.Ingredientes
                    .OrderBy(i => i.Ingrediente.Deposito).ThenBy(i => i.Ingrediente.Descripcion)
                    .Select(i => new IngredientePorEntregar
                    {
                        IdIngrediente = i.IdIngrediente,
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

        await AvisarSobrantesAsync(pendientes);

        var yaEntregadas = await _context.Comandas
            .CountAsync(c => c.Estado == EstadoComanda.Entregada && c.Fecha >= hoy);

        return new BodegaViewModel { Pendientes = pendientes, YaEntregadas = yaEntregadas };
    }

    // A cada ingrediente pendiente se le suma lo que ya hay en la cocina, por lugar
    private async Task AvisarSobrantesAsync(List<ComandaPorEntregar> pendientes)
    {
        var sobrantes = await _context.Sobrantes
            .Where(s => s.FechaCierre == null)
            .GroupBy(s => new { s.IdIngrediente, s.Lugar })
            .Select(g => new { g.Key.IdIngrediente, g.Key.Lugar, Cantidad = g.Sum(s => s.Cantidad) })
            .ToListAsync();

        foreach (var ingrediente in pendientes.SelectMany(c => c.Ingredientes))
            ingrediente.EnCocina = sobrantes
                .Where(s => s.IdIngrediente == ingrediente.IdIngrediente)
                .OrderBy(s => s.Lugar)
                .Select(s => new SobranteEnLugar(s.Lugar, s.Cantidad))
                .ToList();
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
                .Include(c => c.Receta).ThenInclude(r => r.Clasificacion)
                .FirstOrDefaultAsync(c => c.IdComanda == idComanda);

            if (comanda is null)
            {
                resultado.Error = "La comanda no existe.";
                return;
            }

            if (comanda.Estado != EstadoComanda.Pendiente)
            {
                resultado.Error = "Esta comanda ya se entregó.";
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

            AnotarSobrantes(comanda, porFila, usuarioId);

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
