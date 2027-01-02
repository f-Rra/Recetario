using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class IngredienteService : IIngredienteService
{
    private const string PrefijoCodigo = "ING";

    // La lista de la izquierda es angosta: entran más que en una grilla
    private const int IngredientesPorPagina = 25;

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public IngredienteService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    /// <summary>
    /// Todos los que coinciden, sin paginar: lo necesitan el stock —que muestra
    /// los dos depósitos a la vez— y los combos de ingrediente.
    /// </summary>
    public async Task<List<IngredienteListaItem>> ListarAsync(string? busqueda, bool soloDeRecetas = false)
    {
        return ConEstado(await Consulta(busqueda, soloDeRecetas).ToListAsync());
    }

    public async Task<Paginado<IngredienteListaItem>> ListarPaginadoAsync(string? busqueda, int pagina)
    {
        var resultado = await Paginacion.AplicarAsync(Consulta(busqueda), pagina, IngredientesPorPagina);
        ConEstado(resultado.Items);
        return resultado;
    }

    /// <summary>
    /// El desempate por id hace el orden total: dos ingredientes con la misma
    /// descripción no pueden saltar de página ni desaparecer entre dos.
    /// </summary>
    private IQueryable<IngredienteListaItem> Consulta(string? busqueda, bool soloDeRecetas = false)
    {
        var query = _context.Ingredientes.AsQueryable();

        if (soloDeRecetas)
            query = query.Where(i => i.UsaEnRecetas);

        if (!string.IsNullOrWhiteSpace(busqueda))
            query = query.Where(i => i.Codigo.Contains(busqueda) || i.Descripcion.Contains(busqueda));

        return query
            .OrderBy(i => i.Descripcion).ThenBy(i => i.IdIngrediente)
            .Select(i => new IngredienteListaItem
            {
                IdIngrediente = i.IdIngrediente,
                Codigo = i.Codigo,
                Descripcion = i.Descripcion,
                Deposito = i.Deposito,
                Unidad = i.Unidad.Abreviatura,
                StockActual = i.StockActual,
                StockMinimo = i.StockMinimo,
                Proveedor = i.Proveedor
            });
    }

    /// <summary>El estado se resuelve acá: los umbrales viven en el helper.</summary>
    private static List<IngredienteListaItem> ConEstado(List<IngredienteListaItem> items)
    {
        foreach (var item in items)
            item.Estado = StockEstado.De(item.StockActual, item.StockMinimo);

        return items;
    }

    public async Task<IngredienteFormViewModel?> ObtenerAsync(int id)
    {
        return await _context.Ingredientes
            .Where(i => i.IdIngrediente == id)
            .Select(i => new IngredienteFormViewModel
            {
                IdIngrediente = i.IdIngrediente,
                Codigo = i.Codigo,
                Descripcion = i.Descripcion,
                IdUnidad = i.IdUnidad,
                Deposito = i.Deposito,
                StockActual = i.StockActual,
                StockMinimo = i.StockMinimo,
                Proveedor = i.Proveedor
            })
            .FirstOrDefaultAsync();
    }

    public async Task<IngredienteDetalleViewModel?> ObtenerDetalleAsync(int id)
    {
        var ingrediente = await _context.Ingredientes
            .Where(i => i.IdIngrediente == id)
            .Select(i => new
            {
                i.IdIngrediente,
                i.Codigo,
                i.Descripcion,
                i.IdUnidad,
                Unidad = i.Unidad.Abreviatura,
                i.Deposito,
                i.StockActual,
                i.StockMinimo,
                i.Proveedor
            })
            .FirstOrDefaultAsync();

        if (ingrediente is null)
            return null;

        // Saber dónde se usa es lo que decide si se puede tocar o eliminar
        var recetas = await _context.IngredientesReceta
            .Where(ir => ir.IdIngrediente == id)
            .OrderBy(ir => ir.Receta.Nombre)
            .Select(ir => ir.Receta.Nombre)
            .ToListAsync();

        return new IngredienteDetalleViewModel
        {
            IdIngrediente = ingrediente.IdIngrediente,
            Codigo = ingrediente.Codigo,
            Descripcion = ingrediente.Descripcion,
            Unidad = ingrediente.Unidad,
            Deposito = ingrediente.Deposito,
            StockActual = ingrediente.StockActual,
            StockMinimo = ingrediente.StockMinimo,
            Proveedor = ingrediente.Proveedor,
            Estado = StockEstado.De(ingrediente.StockActual, ingrediente.StockMinimo),
            Recetas = recetas,
            Datos = new IngredienteFormViewModel
            {
                IdIngrediente = ingrediente.IdIngrediente,
                Codigo = ingrediente.Codigo,
                Descripcion = ingrediente.Descripcion,
                IdUnidad = ingrediente.IdUnidad,
                Deposito = ingrediente.Deposito,
                StockActual = ingrediente.StockActual,
                StockMinimo = ingrediente.StockMinimo,
                Proveedor = ingrediente.Proveedor
            }
        };
    }

    public Task<List<Unidad>> ListarUnidadesAsync() =>
        _context.Unidades.OrderBy(u => u.Nombre).ToListAsync();

    public async Task<string> GenerarCodigoAsync()
    {
        var codigos = await _context.Ingredientes
            .Where(i => i.Codigo.StartsWith(PrefijoCodigo))
            .Select(i => i.Codigo)
            .ToListAsync();

        var maximo = codigos
            .Select(c => int.TryParse(c.AsSpan(PrefijoCodigo.Length), out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{PrefijoCodigo}{maximo + 1:000}";
    }

    public async Task<int> CrearAsync(IngredienteFormViewModel modelo, string usuarioId)
    {
        // El código se regenera en el POST: el del form pudo quedar viejo si otro admin creó
        // un ingrediente en el medio. Y si se lo llevan justo entre que se calcula y se
        // guarda, se vuelve a intentar con el siguiente
        var ingrediente = await ReintentoPorCodigoRepetido.CrearAsync(
            _context,
            async () => new Ingrediente
            {
                Codigo = await GenerarCodigoAsync(),
                Descripcion = modelo.Descripcion.Trim(),
                IdUnidad = modelo.IdUnidad!.Value,
                Deposito = modelo.Deposito!.Value,
                StockActual = modelo.StockActual,
                StockMinimo = modelo.StockMinimo,
                Proveedor = modelo.Proveedor
            },
            nuevo => _context.Ingredientes.AnyAsync(i => i.Codigo == nuevo.Codigo));

        // El stock inicial también queda auditado
        if (modelo.StockActual > 0)
        {
            _context.MovimientosStock.Add(new MovimientoStock
            {
                IdIngrediente = ingrediente.IdIngrediente,
                Tipo = TipoMovimiento.Entrada,
                Cantidad = modelo.StockActual,
                IdUnidad = ingrediente.IdUnidad,
                Fecha = _reloj.Ahora(),
                UsuarioId = usuarioId,
                Observaciones = "Stock inicial"
            });
            await _context.SaveChangesAsync();
        }

        return ingrediente.IdIngrediente;
    }

    public async Task<bool> EditarAsync(IngredienteFormViewModel modelo)
    {
        var ingrediente = await _context.Ingredientes.FindAsync(modelo.IdIngrediente);
        if (ingrediente is null)
            return false;

        // La pantalla valida antes y muestra el motivo; esto es para que el cambio
        // no pueda entrar por otro camino
        var motivo = await ValidarCambioDeUnidadAsync(ingrediente.IdIngrediente, modelo.IdUnidad!.Value);
        if (motivo is not null)
            throw new InvalidOperationException(motivo);

        ingrediente.Descripcion = modelo.Descripcion.Trim();
        ingrediente.IdUnidad = modelo.IdUnidad!.Value;
        ingrediente.Deposito = modelo.Deposito!.Value;
        // StockActual no se toca: solo se mueve por movimientos auditados
        ingrediente.StockMinimo = modelo.StockMinimo;
        ingrediente.Proveedor = modelo.Proveedor;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<string?> ValidarCambioDeUnidadAsync(int id, int idUnidadNueva)
    {
        var ingrediente = await _context.Ingredientes
            .Where(i => i.IdIngrediente == id)
            .Select(i => new { i.IdUnidad, i.StockActual, Unidad = i.Unidad.Abreviatura })
            .FirstOrDefaultAsync();

        if (ingrediente is null || ingrediente.IdUnidad == idUnidadNueva)
            return null;

        // Las cantidades ya cargadas no se convierten: 5 kg de stock pasarían a ser 5 g,
        // y lo mismo con las recetas y el historial
        string? uso = null;

        var recetas = await _context.IngredientesReceta.CountAsync(x => x.IdIngrediente == id);
        if (recetas > 0)
            uso = $"está en {recetas} receta(s)";
        else if (ingrediente.StockActual != 0)
            uso = "tiene stock cargado";
        else if (await _context.MovimientosStock.AnyAsync(m => m.IdIngrediente == id))
            uso = "tiene movimientos de stock";
        else if (await _context.IngredientesComanda.AnyAsync(c => c.IdIngrediente == id) ||
                 await _context.Modificaciones.AnyAsync(m =>
                     m.IdIngredienteOriginal == id || m.IdIngredienteReemplazo == id))
            uso = "figura en comandas";
        else if (await _context.IngresosDetalle.AnyAsync(d => d.IdIngrediente == id))
            uso = "figura en ingresos";

        return uso is null
            ? null
            : $"No se puede cambiar la unidad: el ingrediente {uso} en {ingrediente.Unidad}. " +
              "Si la unidad está mal, creá un ingrediente nuevo con la correcta.";
    }

    public Task<bool> TieneArticulosAsync(int id) => _context.Articulos.AnyAsync(a => a.IdIngrediente == id);

    public async Task<string?> EliminarAsync(int id)
    {
        var ingrediente = await _context.Ingredientes.FindAsync(id);
        if (ingrediente is null)
            return "El ingrediente no existe.";

        var recetas = await _context.IngredientesReceta.CountAsync(x => x.IdIngrediente == id);
        if (recetas > 0)
            return $"No se puede eliminar: está usado en {recetas} receta(s).";

        var tieneHistorial =
            await _context.MovimientosStock.AnyAsync(m => m.IdIngrediente == id) ||
            await _context.IngredientesComanda.AnyAsync(c => c.IdIngrediente == id) ||
            await _context.IngresosDetalle.AnyAsync(d => d.IdIngrediente == id) ||
            await _context.Modificaciones.AnyAsync(m =>
                m.IdIngredienteOriginal == id || m.IdIngredienteReemplazo == id);

        if (tieneHistorial)
            return "No se puede eliminar: tiene movimientos o historial asociado.";

        _context.Ingredientes.Remove(ingrediente);
        await _context.SaveChangesAsync();
        return null;
    }
}
