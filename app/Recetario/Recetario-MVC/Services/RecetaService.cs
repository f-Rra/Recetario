using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class RecetaService : IRecetaService
{
    private const string PrefijoCodigo = "REC";

    private readonly ApplicationDbContext _context;

    public RecetaService(ApplicationDbContext context)
    {
        _context = context;
    }

    private const int RecetasPorPagina = 12;

    /// <summary>Todas las que coinciden, sin paginar: </summary>
    public async Task<List<RecetaListaItem>> ListarAsync(string? busqueda, int? idClasificacion)
    {
        var texto = Normalizar(busqueda);
        var recetas = await Consulta(texto, idClasificacion).ToListAsync();

        if (texto is not null)
            await CoincidenciaPorIngrediente.ResolverAsync(_context, recetas, texto);

        return recetas;
    }

    public async Task<Paginado<RecetaListaItem>> ListarPaginadoAsync(
        string? busqueda, int? idClasificacion, int pagina)
    {
        var texto = Normalizar(busqueda);
        var resultado = await Paginacion.AplicarAsync(
            Consulta(texto, idClasificacion), pagina, RecetasPorPagina);

        // La aclaración se resuelve solo sobre la página que se está mostrando
        if (texto is not null)
            await CoincidenciaPorIngrediente.ResolverAsync(_context, resultado.Items, texto);

        return resultado;
    }

    private static string? Normalizar(string? busqueda) =>
        string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();

    /// <summary>
    /// El desempate por id hace el orden total: dos recetas con el mismo
    /// nombre no pueden saltar de página ni desaparecer entre dos.
    /// </summary>
    private IQueryable<RecetaListaItem> Consulta(string? texto, int? idClasificacion)
    {
        var query = _context.Recetas.AsQueryable();

        // Un solo buscador para todo: "¿qué recetas llevan lechuga?" se
        // responde escribiendo el ingrediente, igual que en la comandera
        if (texto is not null)
            query = query.Where(r =>
                r.Codigo.Contains(texto) ||
                r.Nombre.Contains(texto) ||
                r.Ingredientes.Any(ir => ir.Ingrediente.Descripcion.Contains(texto)));

        if (idClasificacion.HasValue)
            query = query.Where(r => r.IdClasificacion == idClasificacion.Value);

        return query
            .OrderBy(r => r.Nombre).ThenBy(r => r.IdReceta)
            .Select(r => new RecetaListaItem
            {
                IdReceta = r.IdReceta,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Clasificacion = r.Clasificacion.Nombre,
                PorcionesBase = r.PorcionesBase,
                CantidadIngredientes = r.Ingredientes.Count,
                CantidadPasos = r.Procedimientos.Count,
                Activo = r.Activo
            });
    }

    public async Task<RecetaDetalleViewModel?> ObtenerDetalleAsync(int id)
    {
        var receta = await _context.Recetas
            .Where(r => r.IdReceta == id)
            .Select(r => new RecetaDetalleViewModel
            {
                IdReceta = r.IdReceta,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Clasificacion = r.Clasificacion.Nombre,
                PorcionesBase = r.PorcionesBase,
                PorcentajeEleccion = r.PorcentajeEleccion,
                Activo = r.Activo
            })
            .FirstOrDefaultAsync();

        if (receta is null)
            return null;

        receta.Ingredientes = await _context.IngredientesReceta
            .Where(ir => ir.IdReceta == id)
            .OrderBy(ir => ir.Ingrediente.Descripcion)
            .Select(ir => new IngredienteRecetaItem
            {
                IdIngrediente = ir.IdIngrediente,
                Ingrediente = ir.Ingrediente.Descripcion,
                CantNeta = ir.CantNeta,
                Rendimiento = ir.Rendimiento,
                CantBruta = ir.CantBruta,
                Unidad = ir.Unidad.Abreviatura
            })
            .ToListAsync();

        receta.Pasos = await _context.Procedimientos
            .Where(p => p.IdReceta == id)
            .OrderBy(p => p.NroPaso)
            .Select(p => new PasoItem
            {
                IdProcedimiento = p.IdProcedimiento,
                NroPaso = p.NroPaso,
                Descripcion = p.Descripcion
            })
            .ToListAsync();

        receta.Datos = (await ObtenerFormAsync(id))!;
        receta.NuevoIngrediente.IdReceta = id;
        receta.NuevoPaso.IdReceta = id;
        return receta;
    }

    public async Task<RecetaFormViewModel?> ObtenerFormAsync(int id)
    {
        return await _context.Recetas
            .Where(r => r.IdReceta == id)
            .Select(r => new RecetaFormViewModel
            {
                IdReceta = r.IdReceta,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                IdClasificacion = r.IdClasificacion,
                PorcionesBase = r.PorcionesBase,
                PorcentajeEleccion = r.PorcentajeEleccion,
                Activo = r.Activo
            })
            .FirstOrDefaultAsync();
    }

    public Task<List<Clasificacion>> ListarClasificacionesAsync() =>
        _context.Clasificaciones.OrderBy(c => c.Nombre).ToListAsync();

    public Task<List<Ingrediente>> ListarIngredientesAsync() =>
        _context.Ingredientes.Include(i => i.Unidad).OrderBy(i => i.Descripcion).ToListAsync();

    public async Task<string> GenerarCodigoAsync()
    {
        var codigos = await _context.Recetas
            .Where(r => r.Codigo.StartsWith(PrefijoCodigo))
            .Select(r => r.Codigo)
            .ToListAsync();

        var maximo = codigos
            .Select(c => int.TryParse(c.AsSpan(PrefijoCodigo.Length), out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{PrefijoCodigo}{maximo + 1:000}";
    }

    public async Task<int> CrearAsync(RecetaFormViewModel modelo)
    {
        // El código se calcula en cada intento: si otra persona creó una receta en el medio
        // y se llevó el mismo, se vuelve a pedir el siguiente
        var receta = await ReintentoPorCodigoRepetido.CrearAsync(
            _context,
            async () => new Receta
            {
                Codigo = await GenerarCodigoAsync(),
                Nombre = modelo.Nombre.Trim(),
                IdClasificacion = modelo.IdClasificacion!.Value,
                PorcionesBase = modelo.PorcionesBase!.Value,
                PorcentajeEleccion = modelo.PorcentajeEleccion,
                Activo = modelo.Activo
            },
            nueva => _context.Recetas.AnyAsync(r => r.Codigo == nueva.Codigo));

        return receta.IdReceta;
    }

    public async Task<bool> EditarAsync(RecetaFormViewModel modelo)
    {
        var receta = await _context.Recetas.FindAsync(modelo.IdReceta);
        if (receta is null)
            return false;

        receta.Nombre = modelo.Nombre.Trim();
        receta.IdClasificacion = modelo.IdClasificacion!.Value;
        receta.PorcionesBase = modelo.PorcionesBase!.Value;
        receta.PorcentajeEleccion = modelo.PorcentajeEleccion;
        receta.Activo = modelo.Activo;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<string?> EliminarAsync(int id)
    {
        var receta = await _context.Recetas.FindAsync(id);
        if (receta is null)
            return "La receta no existe.";

        if (await _context.Comandas.AnyAsync(c => c.IdReceta == id))
            return "No se puede eliminar: tiene comandas históricas. Podés desactivarla para sacarla de circulación.";

        // Ingredientes y procedimientos se borran en cascada
        _context.Recetas.Remove(receta);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> AgregarIngredienteAsync(IngredienteRecetaFormViewModel modelo)
    {
        var receta = await _context.Recetas.FindAsync(modelo.IdReceta);
        var ingrediente = await _context.Ingredientes.FindAsync(modelo.IdIngrediente);
        if (receta is null || ingrediente is null)
            return "La receta o el ingrediente no existen.";

        var duplicado = await _context.IngredientesReceta
            .AnyAsync(ir => ir.IdReceta == modelo.IdReceta && ir.IdIngrediente == modelo.IdIngrediente);
        if (duplicado)
            return $"{ingrediente.Descripcion} ya está en la receta. Quitalo primero si querés cambiar la cantidad.";

        var cantNeta = modelo.CantNeta!.Value;
        var rendimiento = modelo.Rendimiento!.Value;

        _context.IngredientesReceta.Add(new IngredienteReceta
        {
            IdReceta = modelo.IdReceta,
            IdIngrediente = modelo.IdIngrediente!.Value,
            CantNeta = cantNeta,
            Rendimiento = rendimiento,
            // Lo que hay que comprar para obtener la cantidad neta con ese desperdicio
            CantBruta = Math.Round(cantNeta / (rendimiento / 100m), 4),
            IdUnidad = ingrediente.IdUnidad
        });
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<bool> QuitarIngredienteAsync(int idReceta, int idIngrediente)
    {
        var item = await _context.IngredientesReceta.FindAsync(idReceta, idIngrediente);
        if (item is null)
            return false;

        _context.IngredientesReceta.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AgregarPasoAsync(PasoFormViewModel modelo)
    {
        if (!await _context.Recetas.AnyAsync(r => r.IdReceta == modelo.IdReceta))
            return false;

        var ultimoPaso = await _context.Procedimientos
            .Where(p => p.IdReceta == modelo.IdReceta)
            .MaxAsync(p => (int?)p.NroPaso) ?? 0;

        _context.Procedimientos.Add(new Procedimiento
        {
            IdReceta = modelo.IdReceta,
            NroPaso = ultimoPaso + 1,
            Descripcion = modelo.Descripcion.Trim()
        });
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> QuitarPasoAsync(int idProcedimiento, int idReceta)
    {
        var paso = await _context.Procedimientos.FindAsync(idProcedimiento);
        if (paso is null || paso.IdReceta != idReceta)
            return false;

        // Borrar y renumerar son tres guardados. Van en una transacción: si alguno falla, se
        // deshace todo. Sin ella la receta podía quedar con un hueco en la numeración o con
        // los pasos en 100001, 100002…
        var estrategia = _context.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            await using var transaccion = await _context.Database.BeginTransactionAsync();

            _context.Procedimientos.Remove(paso);
            await _context.SaveChangesAsync();

            // Renumerar para no dejar huecos. En dos fases (offset temporal) para no
            // chocar con el índice único receta+paso durante los UPDATEs.
            var restantes = await _context.Procedimientos
                .Where(p => p.IdReceta == idReceta)
                .OrderBy(p => p.NroPaso)
                .ToListAsync();

            foreach (var p in restantes)
                p.NroPaso += 100000;
            await _context.SaveChangesAsync();

            for (var i = 0; i < restantes.Count; i++)
                restantes[i].NroPaso = i + 1;
            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();
        });

        return true;
    }
}
