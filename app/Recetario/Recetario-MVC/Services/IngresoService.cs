using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class IngresoService : IIngresoService
{
    private const decimal CantidadMaxima = 999999m;

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public IngresoService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public Task<List<IngresoItem>> ListarAsync(DateOnly desde, DateOnly hasta) =>
        Proyectar(_context.Ingresos
            .Where(i => i.Fecha >= desde && i.Fecha <= hasta)
            .OrderBy(i => i.Fecha).ThenBy(i => i.Proveedor).ThenBy(i => i.IdIngreso));

    public Task<List<IngresoItem>> ListarPorRecibirAsync()
    {
        var hoy = _reloj.Hoy();

        return Proyectar(_context.Ingresos
            .Where(i => i.FechaControl == null && i.Fecha <= hoy)
            .OrderBy(i => i.Fecha).ThenBy(i => i.IdIngreso));
    }

    public Task<List<IngresoItem>> ListarRecibidosHoyAsync()
    {
        var desde = _reloj.Hoy().ToDateTime(TimeOnly.MinValue);

        return Proyectar(_context.Ingresos
            .Where(i => i.FechaControl >= desde)
            .OrderBy(i => i.FechaControl).ThenBy(i => i.IdIngreso));
    }

    private static Task<List<IngresoItem>> Proyectar(IQueryable<Ingreso> ingresos) =>
        ingresos
            .Select(i => new IngresoItem
            {
                IdIngreso = i.IdIngreso,
                Fecha = i.Fecha,
                Proveedor = i.Proveedor,
                FechaControl = i.FechaControl,
                ControladoPor = i.ControladoPor == null ? null : i.ControladoPor.Nombre + " " + i.ControladoPor.Apellido,
                Detalles = i.Detalles
                    .OrderBy(d => d.Ingrediente.Descripcion)
                    .Select(d => new IngresoItemDetalle
                    {
                        IdIngresoDetalle = d.IdIngresoDetalle,
                        IdIngrediente = d.IdIngrediente,
                        Ingrediente = d.Ingrediente.Descripcion,
                        CantidadEsperada = d.CantidadEsperada,
                        CantidadRecibida = d.CantidadRecibida,
                        Unidad = d.Unidad.Abreviatura
                    }).ToList()
            })
            .ToListAsync();

    public async Task<string?> RecibirAsync(
        int idIngreso, string usuarioId, IReadOnlyDictionary<int, decimal> recibido)
    {
        if (recibido.Values.Any(c => c < 0 || c > CantidadMaxima))
            return "Las cantidades recibidas no pueden ser negativas.";

        string? error = null;

        try
        {
            await ReintentoPorConcurrencia.EjecutarAsync(_context, async () =>
                error = await RecibirEnTransaccionAsync(idIngreso, usuarioId, recibido));
        }
        catch (DbUpdateConcurrencyException)
        {
            return "El stock cambió mientras se registraba. Probá de nuevo.";
        }

        return error;
    }

    /// <summary>Un intento: igual que la entrega de una comanda, pero sumando.</summary>
    private async Task<string?> RecibirEnTransaccionAsync(
        int idIngreso, string usuarioId, IReadOnlyDictionary<int, decimal> recibido)
    {
        var estrategia = _context.Database.CreateExecutionStrategy();
        return await estrategia.ExecuteAsync(async () =>
        {
            await using var transaccion = await _context.Database.BeginTransactionAsync();

            var ingreso = await _context.Ingresos
                .Include(i => i.Detalles).ThenInclude(d => d.Ingrediente)
                .FirstOrDefaultAsync(i => i.IdIngreso == idIngreso);

            if (ingreso is null)
                return "El ingreso no existe.";

            if (ingreso.FechaControl is not null)
                return "Este ingreso ya se controló.";

            var renglones = ingreso.Detalles.Select(d => d.IdIngresoDetalle).ToHashSet();
            if (!renglones.SetEquals(recibido.Keys))
                return "Falta informar lo que llegó de algún ingrediente. Revisá y volvé a mandar.";

            var ahora = _reloj.Ahora();
            foreach (var detalle in ingreso.Detalles)
            {
                var cantidad = Math.Round(recibido[detalle.IdIngresoDetalle], 4);
                detalle.CantidadRecibida = cantidad;

                // Lo que no vino no se mueve: el movimiento exige una cantidad mayor a cero
                if (cantidad == 0)
                    continue;

                _context.MovimientosStock.Add(new MovimientoStock
                {
                    IdIngrediente = detalle.IdIngrediente,
                    Tipo = TipoMovimiento.Entrada,
                    Cantidad = cantidad,
                    IdUnidad = detalle.IdUnidad,
                    Fecha = ahora,
                    UsuarioId = usuarioId,
                    Observaciones = $"Ingreso #{ingreso.IdIngreso}"
                });
                detalle.Ingrediente.StockActual += cantidad;
            }

            // Primero el stock y después la marca de controlado, por lo mismo que en las entregas
            await _context.SaveChangesAsync();

            ingreso.FechaControl = ahora;
            ingreso.ControladoPorId = usuarioId;
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();
            return (string?)null;
        });
    }

    public Task<List<IngredienteParaIngreso>> ListarIngredientesAsync() =>
        _context.Ingredientes
            .OrderBy(i => i.Descripcion)
            .Select(i => new IngredienteParaIngreso
            {
                IdIngrediente = i.IdIngrediente,
                Descripcion = i.Descripcion,
                Unidad = i.Unidad.Abreviatura
            })
            .ToListAsync();

    public async Task<string?> CrearAsync(IngresoFormViewModel modelo, string usuarioId)
    {
        if (modelo.Fecha is not DateOnly fecha || modelo.Proveedor is not Proveedor proveedor || !Enum.IsDefined(proveedor))
            return "Elegí la fecha y el proveedor.";

        if (fecha < _reloj.Hoy())
            return "La fecha no puede ser anterior a hoy.";

        var cargados = modelo.Renglones.Where(r => r.IdIngrediente.HasValue || r.Cantidad.HasValue).ToList();

        if (cargados.Count == 0)
            return "Cargá al menos un ingrediente.";

        if (cargados.Any(r => r.IdIngrediente is null || r.Cantidad is null))
            return "Cada renglón necesita el ingrediente y la cantidad.";

        if (cargados.Any(r => r.Cantidad <= 0 || r.Cantidad > CantidadMaxima))
            return "Las cantidades tienen que ser mayores a cero.";

        // El papel puede traer el mismo producto dos veces: se suma
        var cantidades = cargados
            .GroupBy(r => r.IdIngrediente!.Value)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(r => r.Cantidad!.Value), 4));

        var ids = cantidades.Keys.ToList();
        var unidades = await _context.Ingredientes
            .Where(i => ids.Contains(i.IdIngrediente))
            .ToDictionaryAsync(i => i.IdIngrediente, i => i.IdUnidad);

        if (unidades.Count != ids.Count)
            return "Alguno de los ingredientes ya no existe.";

        _context.Ingresos.Add(new Ingreso
        {
            Fecha = fecha,
            Proveedor = proveedor,
            UsuarioId = usuarioId,
            Detalles = cantidades.Select(c => new IngresoDetalle
            {
                IdIngrediente = c.Key,
                CantidadEsperada = c.Value,
                IdUnidad = unidades[c.Key]
            }).ToList()
        });
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> EliminarAsync(int idIngreso)
    {
        var ingreso = await _context.Ingresos
            .Include(i => i.Detalles)
            .FirstOrDefaultAsync(i => i.IdIngreso == idIngreso);

        if (ingreso is null)
            return "El ingreso no existe.";

        if (ingreso.FechaControl is not null)
            return "No se puede eliminar un ingreso ya controlado: su mercadería ya entró al stock.";

        _context.Ingresos.Remove(ingreso);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return "El ingreso cambió mientras se eliminaba. Revisalo de nuevo.";
        }

        return null;
    }
}
