using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ProductoService : IProductoService
{
    private readonly ApplicationDbContext _context;
    private readonly IIngredienteService _ingredientes;

    public ProductoService(ApplicationDbContext context, IIngredienteService ingredientes)
    {
        _context = context;
        _ingredientes = ingredientes;
    }

    public async Task<ProductosPaginaViewModel> ObtenerPaginaAsync(string? busqueda, int? rubro, int? subrubro, int? id)
    {
        var todos = await _context.Ingredientes
            .OrderBy(i => i.Descripcion).ThenBy(i => i.IdIngrediente)
            .Select(i => new
            {
                i.IdIngrediente,
                i.Codigo,
                i.Descripcion,
                Unidad = i.Unidad.Abreviatura,
                i.StockActual,
                i.StockMinimo,
                i.IdSubrubro,
                IdRubro = i.Subrubro == null ? (int?)null : i.Subrubro.IdRubro
            })
            .ToListAsync();

        var rubros = await _context.Rubros.Include(r => r.Subrubros).OrderBy(r => r.Orden).ThenBy(r => r.Nombre).ToListAsync();

        var pagina = new ProductosPaginaViewModel
        {
            Busqueda = busqueda?.Trim(),
            Total = todos.Count,
            TotalSinRubro = todos.Count(i => i.IdSubrubro is null),
            Rubros = rubros.Select(r => new RubroOpcion(
                r.IdRubro, r.Nombre, todos.Count(i => i.IdRubro == r.IdRubro),
                r.Subrubros.OrderBy(s => s.Orden).ThenBy(s => s.Nombre)
                    .Select(s => new SubrubroOpcion(s.IdSubrubro, s.Nombre, todos.Count(i => i.IdSubrubro == s.IdSubrubro)))
                    .ToList())).ToList(),
            Nuevo = new ProductoFormViewModel { Codigo = await _ingredientes.GenerarCodigoAsync() }
        };

        var pedido = todos.FirstOrDefault(i => i.IdIngrediente == id);
        pagina.Rubro = rubro
            ?? (pedido is null ? rubros.FirstOrDefault()?.IdRubro ?? 0 : pedido.IdRubro ?? ProductosPaginaViewModel.SinRubro);
        pagina.Subrubro = subrubro;

        // La búsqueda mira en todos los rubros: quien busca no sabe dónde quedó
        var visibles = !string.IsNullOrEmpty(pagina.Busqueda)
            ? todos.Where(i => i.Descripcion.Contains(pagina.Busqueda, StringComparison.CurrentCultureIgnoreCase)
                               || i.Codigo.Contains(pagina.Busqueda, StringComparison.OrdinalIgnoreCase))
            : pagina.Rubro == ProductosPaginaViewModel.SinRubro ? todos.Where(i => i.IdSubrubro is null)
            : pagina.Rubro == 0 ? todos
            : todos.Where(i => i.IdRubro == pagina.Rubro && (subrubro is null || i.IdSubrubro == subrubro));

        var nombres = rubros.SelectMany(r => r.Subrubros).ToDictionary(
            s => s.IdSubrubro,
            s => pagina.Rubro == s.IdRubro && string.IsNullOrEmpty(pagina.Busqueda) ? s.Nombre : $"{s.Rubro.Nombre} · {s.Nombre}");
        var posicion = rubros.SelectMany(r => r.Subrubros.OrderBy(s => s.Orden).ThenBy(s => s.Nombre))
            .Select((s, n) => (s.IdSubrubro, n)).ToDictionary(x => x.IdSubrubro, x => x.n);

        // Por subrubro, en el orden de la planilla, y adentro por nombre
        pagina.Lista = visibles
            .OrderBy(i => i.IdSubrubro is { } s ? posicion[s] : int.MaxValue)
            .Select(i => new ProductoListaItem(
                i.IdIngrediente, i.Descripcion, i.Unidad, i.StockActual,
                StockEstado.De(i.StockActual, i.StockMinimo) != StockEstado.Normal,
                i.IdSubrubro is { } s ? nombres[s] : "Sin rubro"))
            .ToList();

        var elegido = pagina.Lista.Any(i => i.IdIngrediente == id) ? id : pagina.Lista.FirstOrDefault()?.IdIngrediente;
        if (elegido is not null)
            pagina.Seleccionado = await ObtenerDetalleAsync(elegido.Value);

        return pagina;
    }

    private async Task<ProductoDetalleViewModel> ObtenerDetalleAsync(int id)
    {
        var i = await _context.Ingredientes
            .Include(x => x.Unidad)
            .Include(x => x.Subrubro!).ThenInclude(s => s.Rubro)
            .Include(x => x.Articulos)
            .FirstAsync(x => x.IdIngrediente == id);

        var articulos = i.Articulos.OrderBy(a => a.Orden).ThenBy(a => a.IdArticulo).ToList();
        var principal = articulos.FirstOrDefault(a => a.Activo);

        return new ProductoDetalleViewModel
        {
            Datos = new ProductoFormViewModel
            {
                IdIngrediente = i.IdIngrediente,
                Codigo = i.Codigo,
                Descripcion = i.Descripcion,
                IdUnidad = i.IdUnidad,
                Deposito = i.Deposito,
                StockActual = i.StockActual,
                StockMinimo = i.StockMinimo,
                Proveedor = i.Proveedor,
                IdSubrubro = i.IdSubrubro,
                UsaEnRecetas = i.UsaEnRecetas
            },
            Unidad = i.Unidad.Abreviatura,
            Rubro = i.Subrubro?.Rubro.Nombre,
            Subrubro = i.Subrubro?.Nombre,
            IdRubro = i.Subrubro?.IdRubro,
            Falta = StockEstado.De(i.StockActual, i.StockMinimo) != StockEstado.Normal,
            Recetas = await _context.IngredientesReceta.CountAsync(x => x.IdIngrediente == id),
            Articulos = articulos
                .Select(a => new ArticuloFila(
                    a.IdArticulo, a.Marca, a.Envase, a.SueltasPorEnvase, a.Contenido, a.Activo, a == principal))
                .ToList()
        };
    }

    public async Task<int> CrearAsync(ProductoFormViewModel modelo, string usuarioId)
    {
        var id = await _ingredientes.CrearAsync(modelo, usuarioId);
        var producto = await _context.Ingredientes.FirstAsync(i => i.IdIngrediente == id);
        producto.UsaEnRecetas = modelo.UsaEnRecetas;
        producto.IdSubrubro = modelo.IdSubrubro;
        await _context.SaveChangesAsync();
        return id;
    }

    public async Task<string?> EditarAsync(ProductoFormViewModel modelo)
    {
        var motivo = await _ingredientes.ValidarCambioDeUnidadAsync(modelo.IdIngrediente, modelo.IdUnidad!.Value);
        if (motivo is not null)
            return motivo;

        var producto = await _context.Ingredientes.Include(i => i.Articulos)
            .FirstOrDefaultAsync(i => i.IdIngrediente == modelo.IdIngrediente);
        if (producto is null)
            return "El producto no existe.";

        producto.UsaEnRecetas = modelo.UsaEnRecetas;

        // Los artículos acompañan al producto solo cuando se lo cambia de lugar
        if (modelo.IdSubrubro is { } subrubro && subrubro != producto.IdSubrubro)
        {
            producto.IdSubrubro = subrubro;
            foreach (var articulo in producto.Articulos)
                articulo.IdSubrubro = subrubro;
        }

        await _ingredientes.EditarAsync(modelo);
        return null;
    }

    public async Task<string?> GuardarArticuloAsync(ArticuloFormViewModel modelo)
    {
        var producto = await _context.Ingredientes.Include(i => i.Articulos)
            .FirstOrDefaultAsync(i => i.IdIngrediente == modelo.IdIngrediente);
        if (producto is null)
            return "El producto no existe.";

        var marca = Limpio(modelo.Marca);
        var articulo = producto.Articulos.FirstOrDefault(a => a.IdArticulo == modelo.IdArticulo);

        if (articulo is null)
        {
            if (modelo.IdArticulo != 0)
                return "El artículo no existe.";
            if (producto.IdSubrubro is not { } subrubro)
                return "Primero elegí el rubro del producto y guardá.";

            var texto = marca is null ? producto.Descripcion : $"{producto.Descripcion} - {marca}";
            articulo = new Articulo
            {
                Descripcion = texto.Length <= 120 ? texto : texto[..120],
                IdSubrubro = subrubro,
                Orden = 1 + await _context.Articulos.Where(a => a.IdSubrubro == subrubro).MaxAsync(a => (int?)a.Orden) ?? 1
            };
            producto.Articulos.Add(articulo);
        }

        articulo.Marca = marca;
        articulo.Envase = Limpio(modelo.Envase);
        articulo.SueltasPorEnvase = modelo.SueltasPorEnvase;
        articulo.Contenido = modelo.Contenido;
        articulo.Activo = modelo.Activo;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<bool> HacerPrincipalAsync(int idArticulo)
    {
        var elegido = await _context.Articulos.FindAsync(idArticulo);
        if (elegido is null || !elegido.Activo)
            return false;

        var principal = await _context.Articulos
            .Where(a => a.IdIngrediente == elegido.IdIngrediente && a.Activo)
            .OrderBy(a => a.Orden).ThenBy(a => a.IdArticulo)
            .FirstAsync();

        // Cambian de lugar entre ellos; los demás quedan donde están en la estantería
        if (principal != elegido)
        {
            if (principal.Orden == elegido.Orden)
                elegido.Orden--;
            else
                (principal.Orden, elegido.Orden) = (elegido.Orden, principal.Orden);
            await _context.SaveChangesAsync();
        }

        return true;
    }

    private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
