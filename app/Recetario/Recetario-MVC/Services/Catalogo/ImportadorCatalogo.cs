using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;

namespace RecetarioMVC.Services.Catalogo;

/// <summary>
/// Carga rubros, subrubros, ingredientes y artículos desde el catálogo. Se puede repetir a medida
/// que se completa el archivo: lo que ya está se actualiza, lo vacío no borra nada y el stock no
/// se toca. Los nombres se comparan sin tildes ni mayúsculas, para poder corregirlos después.
/// </summary>
public class ImportadorCatalogo
{
    // Lo que de entrada se guarda en cámara; el resto va a bodega. Se corrige en cada ingrediente
    private static readonly HashSet<string> RubrosDeCamara =
    [
        "frutas y verduras", "carnes", "aves", "pescados", "lacteos", "fiambres", "helados",
        "supercongelados", "pastas"
    ];

    // Lo que de entrada no aparece en cocina. También se corrige en cada producto
    private static readonly HashSet<string> RubrosFueraDeRecetas = ["descartables", "limpieza", "golosinas", "bebidas"];

    private readonly ApplicationDbContext _context;
    private readonly IIngredienteService _ingredientes;

    public ImportadorCatalogo(ApplicationDbContext context, IIngredienteService ingredientes)
    {
        _context = context;
        _ingredientes = ingredientes;
    }

    public async Task<ResumenImportacion> ImportarAsync(IReadOnlyList<FilaCatalogo> filas)
    {
        var resumen = new ResumenImportacion();
        var unidades = await _context.Unidades.ToListAsync();
        var rubros = (await _context.Rubros.Include(r => r.Subrubros).ToListAsync())
            .ToDictionary(r => Clave(r.Nombre));
        var ingredientes = (await _context.Ingredientes.Include(i => i.Articulos).ToListAsync())
            .GroupBy(i => Clave(i.Descripcion))
            .ToDictionary(g => g.Key, g => g.First());
        var siguienteCodigo = int.Parse((await _ingredientes.GenerarCodigoAsync())[3..]);

        var completas = new List<FilaCatalogo>();
        foreach (var fila in filas)
        {
            if (fila.Rubro.Length == 0 || fila.Subrubro.Length == 0 || fila.Ingrediente.Length == 0)
                resumen.Avisos.Add($"Renglón {fila.Numero}: sin rubro, subrubro o ingrediente; no se cargó.");
            else
                completas.Add(fila);
        }

        var sinUnidad = 0;
        var ordenRubro = 0;
        var ordenSubrubro = new Dictionary<Rubro, int>();
        var ordenArticulo = new Dictionary<Subrubro, int>();
        var vistos = new Dictionary<Subrubro, int>();
        var rubrosVistos = new HashSet<Rubro>();
        var usados = new HashSet<Articulo>();

        foreach (var grupo in completas.GroupBy(f => Clave(f.Ingrediente)))
        {
            var primera = grupo.First();
            var unidadDelArchivo = grupo.Select(f => Unidad(f.Medida)).FirstOrDefault(u => u is not null);

            if (!ingredientes.TryGetValue(grupo.Key, out var ingrediente))
            {
                var unidad = unidadDelArchivo ?? Unidad("u")!;
                if (unidadDelArchivo is null)
                    sinUnidad++;

                ingrediente = new Ingrediente
                {
                    Codigo = $"ING{siguienteCodigo++:000}",
                    Descripcion = Recortar(primera.Ingrediente, 100),
                    IdUnidad = unidad.IdUnidad,
                    Unidad = unidad,
                    UsaEnRecetas = !RubrosFueraDeRecetas.Contains(Clave(primera.Rubro)),
                    Deposito = RubrosDeCamara.Contains(Clave(primera.Rubro)) ? Deposito.Camara : Deposito.Bodega
                };
                _context.Ingredientes.Add(ingrediente);
                ingredientes[grupo.Key] = ingrediente;
                resumen.IngredientesNuevos++;
            }
            else
            {
                ingrediente.Descripcion = Recortar(primera.Ingrediente, 100);
                var actual = unidades.First(u => u.IdUnidad == ingrediente.IdUnidad);
                if (unidadDelArchivo is not null && !Unidades.SonEquivalentes(actual.Abreviatura, unidadDelArchivo.Abreviatura))
                {
                    var motivo = await _ingredientes.ValidarCambioDeUnidadAsync(ingrediente.IdIngrediente, unidadDelArchivo.IdUnidad);
                    if (motivo is null)
                    {
                        ingrediente.IdUnidad = unidadDelArchivo.IdUnidad;
                        ingrediente.Unidad = unidadDelArchivo;
                    }
                    else
                        resumen.Avisos.Add($"{ingrediente.Descripcion}: {motivo}");
                }
            }
        }

        // En el orden del archivo, que es el de la planilla
        foreach (var fila in completas)
        {
            if (!rubros.TryGetValue(Clave(fila.Rubro), out var rubro))
            {
                rubro = new Rubro();
                _context.Rubros.Add(rubro);
                rubros[Clave(fila.Rubro)] = rubro;
                resumen.RubrosNuevos++;
            }
            if (rubrosVistos.Add(rubro))
            {
                rubro.Nombre = Recortar(fila.Rubro, 60);
                rubro.Orden = ++ordenRubro;
            }

            var subrubro = rubro.Subrubros.FirstOrDefault(s => Clave(s.Nombre) == Clave(fila.Subrubro));
            if (subrubro is null)
            {
                subrubro = new Subrubro { Rubro = rubro };
                rubro.Subrubros.Add(subrubro);
                resumen.SubrubrosNuevos++;
            }
            if (!vistos.ContainsKey(subrubro))
            {
                vistos[subrubro] = 0;
                ordenSubrubro[rubro] = ordenSubrubro.GetValueOrDefault(rubro) + 1;
                subrubro.Nombre = Recortar(fila.Subrubro, 60);
                subrubro.Orden = ordenSubrubro[rubro];
            }

            var ingrediente = ingredientes[Clave(fila.Ingrediente)];
            var texto = Recortar(new[] { fila.Polaris, fila.Detalle, fila.Ingrediente }.First(t => t.Length > 0), 120);

            // Si dos renglones dicen lo mismo son dos artículos: cada uno toma uno distinto
            var articulo = ingrediente.Articulos.FirstOrDefault(a => Clave(a.Descripcion) == Clave(texto) && !usados.Contains(a));
            if (articulo is null)
            {
                articulo = new Articulo { Ingrediente = ingrediente };
                ingrediente.Articulos.Add(articulo);
                resumen.ArticulosNuevos++;
            }
            else
                resumen.ArticulosActualizados++;
            usados.Add(articulo);

            articulo.Descripcion = texto;
            articulo.Subrubro = subrubro;
            // El producto se lista donde está su primer artículo; si ya tiene lugar, no se mueve
            if (ingrediente.IdSubrubro is null)
                ingrediente.Subrubro ??= subrubro;
            articulo.Orden = ordenArticulo[subrubro] = ordenArticulo.GetValueOrDefault(subrubro) + 1;
            Completar(articulo, fila, unidades.First(u => u.IdUnidad == ingrediente.IdUnidad), resumen);
        }

        if (sinUnidad > 0)
            resumen.Avisos.Add($"{sinUnidad} ingredientes sin medida en el archivo quedaron en unidades (u).");

        await _context.SaveChangesAsync();
        return resumen;

        Unidad? Unidad(string abreviatura) =>
            unidades.FirstOrDefault(u => u.Abreviatura.Equals(abreviatura, StringComparison.OrdinalIgnoreCase));
    }

    // Solo escribe lo que el archivo trae: una celda vacía no borra lo que ya se sabía
    private static void Completar(Articulo articulo, FilaCatalogo fila, Unidad unidad, ResumenImportacion resumen)
    {
        if (fila.Marca.Length > 0)
            articulo.Marca = Recortar(fila.Marca, 60);
        if (fila.Envase.Length > 0)
            articulo.Envase = Recortar(fila.Envase, 20);

        if (fila.SeCompra.Length > 0)
            articulo.Activo = Clave(fila.SeCompra) != "no";

        if (fila.Sueltas.Length > 0)
        {
            if (Numero(fila.Sueltas) is { } sueltas && sueltas == Math.Floor(sueltas))
                articulo.SueltasPorEnvase = (int)sueltas;
            else
                resumen.Avisos.Add($"Renglón {fila.Numero}: \"{fila.Sueltas}\" no es una cantidad de sueltas.");
        }

        if (fila.Contenido.Length == 0)
            return;

        var medida = fila.Medida.Length > 0 ? fila.Medida : unidad.Abreviatura;
        if (Numero(fila.Contenido) is not { } contenido)
            resumen.Avisos.Add($"Renglón {fila.Numero}: \"{fila.Contenido}\" no es un contenido.");
        else if (Unidades.Convertir(contenido, medida, unidad.Abreviatura) is { } convertido && convertido > 0)
            articulo.Contenido = convertido;
        else
            resumen.Avisos.Add($"Renglón {fila.Numero}: {contenido} {medida} no se puede pasar a {unidad.Abreviatura}, " +
                               $"la unidad de {fila.Ingrediente}.");
    }

    // Acepta coma o punto decimal, que es como vienen mezclados en el archivo
    private static decimal? Numero(string texto) =>
        decimal.TryParse(texto.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n > 0
            ? n
            : null;

    private static string Recortar(string texto, int largo) => texto.Length <= largo ? texto : texto[..largo];

    private static string Clave(string texto)
    {
        var sinTildes = texto.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Join(' ', new string(sinTildes.ToArray()).ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
