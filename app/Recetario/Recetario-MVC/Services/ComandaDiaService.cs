using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ComandaDiaService : IComandaDiaService
{
    private const string YaPaso = "Ese día ya pasó: no se puede cambiar.";

    private readonly ApplicationDbContext _context;
    private readonly IComandaService _comandas;
    private readonly IEntregaService _entregas;
    private readonly TimeProvider _reloj;

    public ComandaDiaService(
        ApplicationDbContext context, IComandaService comandas, IEntregaService entregas, TimeProvider reloj)
    {
        _context = context;
        _comandas = comandas;
        _entregas = entregas;
        _reloj = reloj;
    }

    // Todas las filas del día, también las quitadas
    private IQueryable<Comanda> DelDia(DateOnly fecha) =>
        _context.Comandas.IgnoreQueryFilters().Where(c => c.Fecha == fecha);

    // ================= Armado =================

    private async Task SincronizarAsync(DateOnly fecha, string usuarioId)
    {
        var filas = await DelDia(fecha).ToListAsync();

        var recetas = await _context.MenuItems
            .Where(m => m.Fecha == fecha && m.Receta.Activo)
            .OrderBy(m => m.Fila).ThenBy(m => m.Receta.Nombre)
            .Select(m => m.IdReceta)
            .ToListAsync();

        // Las fijas salen todos los días sin estar en el menú; un día sin nada cargado queda vacío
        if (recetas.Count > 0 || filas.Count > 0)
        {
            var fijas = await _context.Recetas
                .Where(r => r.Activo && r.Fija && SectoresDelMenu.ConFijas.Contains(r.Clasificacion.Nombre))
                .OrderBy(r => r.Clasificacion.Nombre).ThenBy(r => r.Nombre)
                .Select(r => r.IdReceta)
                .ToListAsync();
            recetas.AddRange(fijas.Except(recetas).ToList());
        }

        // Los platos que se cambiaron en el menú salen del día
        var reemplazadas = await _context.MenuCambios
            .Where(c => c.Fecha == fecha)
            .Select(c => c.IdRecetaAnterior)
            .ToListAsync();

        foreach (var fila in filas.Where(f => !f.Agregada && !recetas.Contains(f.IdReceta)
                                             && f.Estado == EstadoComanda.Pendiente))
        {
            if (fila.Borrador)
            {
                await BorrarAsync(fila);
            }
            else if (!fila.Quitada && reemplazadas.Contains(fila.IdReceta))
            {
                fila.Quitada = true;
                fila.Cambiada = true;
            }
        }

        await _context.SaveChangesAsync();

        var faltan = recetas.Except(filas.Select(f => f.IdReceta)).ToList();
        if (faltan.Count > 0)
            await CrearAsync(fecha, faltan, usuarioId);
    }

    private async Task BorrarAsync(Comanda fila)
    {
        var id = fila.IdComanda;
        _context.IngredientesComanda.RemoveRange(
            await _context.IngredientesComanda.Where(i => i.IdComanda == id).ToListAsync());
        _context.Modificaciones.RemoveRange(
            await _context.Modificaciones.Where(m => m.IdComanda == id).ToListAsync());
        _context.PasosComanda.RemoveRange(
            await _context.PasosComanda.Where(p => p.IdComanda == id).ToListAsync());
        _context.Comandas.Remove(fila);
    }

    /// <summary>Crea en borrador las comandas de esas recetas.</summary>
    /// <returns>Por qué no se pudo, o null.</returns>
    private async Task<string?> CrearAsync(
        DateOnly fecha, List<int> recetas, string usuarioId,
        int? porciones = null, int? idPersona = null, bool agregada = false)
    {
        var carrito = new CarritoComanda { Fecha = fecha };
        foreach (var idReceta in recetas)
        {
            var item = await _comandas.ObtenerParaCarritoAsync(idReceta);
            if (item is not null)
                carrito.Items.Add(item);
        }

        if (carrito.EstaVacio)
            return "La receta no existe o está dada de baja.";

        await _comandas.CompletarPorcionesAsync(carrito, fecha);
        foreach (var item in carrito.Items)
        {
            // Sin un día parecido en el historial se arranca de las porciones de la receta
            item.Porciones = porciones ?? item.PorcionesDe ?? item.PorcionesBase;
            item.IdPersonaElegida = idPersona;
        }

        // Un sector sin nadie a cargo toma a la primera persona: se cambia en la pantalla
        var cubiertos = await _context.Personas
            .SelectMany(p => p.Sectores.Select(s => s.IdClasificacion))
            .Distinct()
            .ToListAsync();
        var primera = await _context.Personas.OrderBy(p => p.IdPersona).Select(p => (int?)p.IdPersona).FirstOrDefaultAsync();
        foreach (var item in carrito.Items.Where(i => !cubiertos.Contains(i.IdClasificacion)))
            item.IdPersonaElegida ??= primera;

        var resultado = await _comandas.GenerarAsync(carrito, usuarioId, borrador: true);
        if (!resultado.Ok)
            return resultado.Error;

        if (agregada)
        {
            var nuevas = await _context.Comandas.Where(c => resultado.IdsComandas.Contains(c.IdComanda)).ToListAsync();
            nuevas.ForEach(c => c.Agregada = true);
            await _context.SaveChangesAsync();
        }

        return null;
    }

    // ================= Consulta =================

    public async Task<ComandaDiaViewModel> ObtenerAsync(DateOnly fecha, string usuarioId)
    {
        var hoy = _reloj.Hoy();
        if (fecha >= hoy)
            await SincronizarAsync(fecha, usuarioId);

        var modelo = new ComandaDiaViewModel { Fecha = fecha, Hoy = hoy };

        var comandas = await _context.Comandas
            .Where(c => c.Fecha == fecha)
            .Include(c => c.Receta)
            .Include(c => c.Persona)
            .Include(c => c.Ingredientes).ThenInclude(i => i.Ingrediente).ThenInclude(i => i.Unidad)
            .Include(c => c.Ingredientes).ThenInclude(i => i.Unidad)
            .Include(c => c.Modificaciones)
            .AsNoTracking()
            .ToListAsync();

        var (estados, impresos) = await EstadosAsync(fecha.Lunes(), fecha.Lunes().AddDays(4));
        modelo.Semana = Enumerable.Range(0, 5).Select(i => fecha.Lunes().AddDays(i))
            .Select(d => new DiaDeLaSemana(d, estados.GetValueOrDefault(d).Dia))
            .ToList();

        var delDia = estados.GetValueOrDefault(fecha);
        modelo.Estado = delDia.Dia;
        modelo.Impresa = impresos.Contains(fecha);

        var faltantes = FaltantesDe(comandas);
        modelo.Faltantes = faltantes.Values.Select(f => f.Nombre).OrderBy(n => n).ToList();

        var activas = await _context.Recetas
            .Where(r => r.Activo)
            .OrderBy(r => r.Nombre)
            .Select(r => new { r.IdReceta, r.Nombre, r.IdClasificacion })
            .ToListAsync();
        var enElDia = comandas.Select(c => c.IdReceta).ToHashSet();
        var sectores = await _context.Clasificaciones.ToListAsync();

        modelo.Sectores = sectores
            .OrderBy(s => NombresDeSector.OrdenEnComanda(s.Nombre))
            .Select(s => new SectorDeComanda
            {
                IdClasificacion = s.IdClasificacion,
                Titulo = s.Nombre == "Plato Principal" ? "Plato principal" : NombresDeSector.Plural(s.Nombre),
                Estado = delDia.Sectores?.GetValueOrDefault(s.IdClasificacion) ?? EstadoImpresion.SinNada,
                Recetas = comandas.Where(c => c.Receta.IdClasificacion == s.IdClasificacion)
                    .OrderByDescending(c => c.Receta.Fija).ThenBy(c => c.IdComanda)
                    .Select(c => Receta(c, faltantes))
                    .ToList(),
                Otras = activas.Where(r => r.IdClasificacion == s.IdClasificacion && !enElDia.Contains(r.IdReceta))
                    .Select(r => new OpcionIdNombre(r.IdReceta, r.Nombre))
                    .ToList()
            })
            // La decoración solo aparece el día que lleva
            .Where(s => s.Recetas.Count > 0 || sectores.First(x => x.IdClasificacion == s.IdClasificacion).Nombre != "Decoración")
            .ToList();

        modelo.SectoresCambiados = modelo.Sectores
            .Where(s => s.Estado == EstadoImpresion.Cambio).Select(s => s.Titulo).ToList();

        modelo.Personas = await _context.Personas
            .OrderBy(p => p.Nombre).ThenBy(p => p.Apellido)
            .Select(p => new OpcionIdNombre(p.IdPersona, p.Nombre + " " + p.Apellido))
            .ToListAsync();
        modelo.Ingredientes = await _context.Ingredientes
            .Where(i => i.UsaEnRecetas || _context.IngredientesReceta.Any(r => r.IdIngrediente == i.IdIngrediente))
            .OrderBy(i => i.Descripcion)
            .Select(i => new IngredienteOpcion(i.IdIngrediente, i.Descripcion, i.Unidad.Abreviatura))
            .ToListAsync();

        return modelo;
    }

    private static RecetaDelDia Receta(Comanda c, Dictionary<int, (string Nombre, string Hay)> faltantes)
    {
        var entregada = c.Estado == EstadoComanda.Entregada;
        return new RecetaDelDia
        {
            IdComanda = c.IdComanda,
            IdReceta = c.IdReceta,
            Nombre = c.Receta.Nombre,
            Fija = c.Receta.Fija,
            Porciones = c.Porciones,
            IdPersona = c.IdPersona,
            Responsable = c.Persona.Nombre + " " + c.Persona.Apellido,
            Entregada = entregada,
            Lineas = c.Ingredientes.OrderBy(i => i.IdIngredienteComanda).Select(i =>
            {
                var cambio = c.Modificaciones.FirstOrDefault(m =>
                    m.IdIngredienteReemplazo == i.IdIngrediente &&
                    m.Tipo is TipoModificacion.Sustitucion or TipoModificacion.Adicion);
                return new LineaDeComanda
                {
                    IdOriginal = cambio is null ? i.IdIngrediente : cambio.IdIngredienteOriginal,
                    IdIngrediente = i.IdIngrediente,
                    Nombre = i.Ingrediente.Descripcion,
                    Unidad = i.Unidad.Abreviatura,
                    Cantidad = i.Cantidad,
                    Hay = !entregada && faltantes.TryGetValue(i.IdIngrediente, out var f) ? f.Hay : null
                };
            }).ToList()
        };
    }

    /// <summary>Lo que no alcanza sumando todo lo que falta entregar ese día.</summary>
    private static Dictionary<int, (string Nombre, string Hay)> FaltantesDe(List<Comanda> comandas) =>
        comandas
            .Where(c => c.Estado == EstadoComanda.Pendiente)
            .SelectMany(c => c.Ingredientes)
            .GroupBy(i => i.IdIngrediente)
            .Select(g => new
            {
                Id = g.Key,
                g.First().Ingrediente,
                Pide = g.Sum(i => Unidades.Convertir(i.Cantidad, i.Unidad.Abreviatura, i.Ingrediente.Unidad.Abreviatura)
                                  ?? i.Cantidad)
            })
            .Where(x => x.Ingrediente.StockActual < x.Pide)
            .ToDictionary(x => x.Id, x => (x.Ingrediente.Descripcion,
                FormatoCantidad.Formatear(x.Ingrediente.StockActual, x.Ingrediente.Unidad.Abreviatura)));

    /// <summary>El estado de cada día y de sus sectores, y qué días ya se imprimieron.</summary>
    private async Task<(Dictionary<DateOnly, (EstadoImpresion Dia, Dictionary<int, EstadoImpresion> Sectores)>, HashSet<DateOnly>)>
        EstadosAsync(DateOnly desde, DateOnly hasta)
    {
        var filas = await _context.Comandas.IgnoreQueryFilters()
            .Where(c => c.Fecha >= desde && c.Fecha <= hasta)
            .Select(c => new { c.Fecha, c.Receta.IdClasificacion, c.Estado, c.Borrador, c.Cambiada, c.Quitada })
            .ToListAsync();

        var impresos = filas.Where(f => !f.Borrador).Select(f => f.Fecha).ToHashSet();

        var estados = filas.GroupBy(f => f.Fecha).ToDictionary(dia => dia.Key, dia =>
        {
            var impreso = impresos.Contains(dia.Key);
            var sectores = dia.GroupBy(f => f.IdClasificacion).ToDictionary(s => s.Key, s =>
            {
                var activas = s.Where(f => !f.Quitada).ToList();
                if (s.Any(f => f.Cambiada || (impreso && f.Borrador && !f.Quitada)))
                    return EstadoImpresion.Cambio;
                if (activas.Count == 0)
                    return EstadoImpresion.SinNada;
                if (activas.All(f => f.Estado == EstadoComanda.Entregada))
                    return EstadoImpresion.Entregada;
                return impreso ? EstadoImpresion.Impresa : EstadoImpresion.SinImprimir;
            });

            var conAlgo = sectores.Values.Where(e => e != EstadoImpresion.SinNada).ToList();
            var delDia = conAlgo.Count == 0 ? EstadoImpresion.SinNada
                : conAlgo.Contains(EstadoImpresion.Cambio) ? EstadoImpresion.Cambio
                : conAlgo.All(e => e == EstadoImpresion.Entregada) ? EstadoImpresion.Entregada
                : impreso ? EstadoImpresion.Impresa
                : EstadoImpresion.SinImprimir;
            return (delDia, sectores);
        });

        return (estados, impresos);
    }

    // ================= Cambios =================

    /// <summary>La comanda si todavía se puede tocar, o por qué no.</summary>
    private async Task<(Comanda? Comanda, string? Error)> EditableAsync(int idComanda)
    {
        var comanda = await _context.Comandas.FirstOrDefaultAsync(c => c.IdComanda == idComanda);
        if (comanda is null)
            return (null, "Esa receta ya no está en el día.");
        if (comanda.Estado == EstadoComanda.Entregada)
            return (null, "La bodega ya la entregó: no se puede cambiar.");
        if (comanda.Fecha < _reloj.Hoy())
            return (null, YaPaso);
        return (comanda, null);
    }

    private static void MarcarCambio(Comanda comanda) => comanda.Cambiada = !comanda.Borrador;

    private async Task<List<ModificacionCarrito>> ModificacionesAsync(int idComanda, decimal factor) =>
        (await _context.Modificaciones.Where(m => m.IdComanda == idComanda).ToListAsync())
        .Select(m => new ModificacionCarrito
        {
            Tipo = m.Tipo,
            IdIngredienteOriginal = m.IdIngredienteOriginal,
            IdIngredienteReemplazo = m.IdIngredienteReemplazo,
            // Lo que se cambió a mano acompaña a las porciones
            Cantidad = m.Cantidad * factor
        })
        .ToList();

    public async Task<string?> CambiarPorcionesAsync(int idComanda, int porciones)
    {
        var (comanda, error) = await EditableAsync(idComanda);
        if (comanda is null)
            return error;
        if (porciones is <= 0 or > 100000)
            return "Las porciones tienen que ser un número mayor a cero.";
        if (porciones == comanda.Porciones)
            return null;

        var modificaciones = await ModificacionesAsync(idComanda, porciones / (decimal)comanda.Porciones);
        MarcarCambio(comanda);
        await _comandas.RehacerAsync(comanda, porciones, modificaciones);
        return null;
    }

    public async Task<string?> CambiarResponsableAsync(int idComanda, int idPersona)
    {
        var (comanda, error) = await EditableAsync(idComanda);
        if (comanda is null)
            return error;
        if (!await _context.Personas.AnyAsync(p => p.IdPersona == idPersona))
            return "Esa persona no está en el equipo.";
        if (comanda.IdPersona == idPersona)
            return null;

        comanda.IdPersona = idPersona;
        MarcarCambio(comanda);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ModificarAsync(int idComanda, IReadOnlyList<LineaForm> lineas)
    {
        var (comanda, error) = await EditableAsync(idComanda);
        if (comanda is null)
            return error;

        if (lineas.Count == 0)
            return "Tiene que quedar al menos un ingrediente.";
        if (lineas.Any(l => l.Cantidad <= 0))
            return "Todas las cantidades tienen que ser mayores a cero.";
        if (lineas.GroupBy(l => l.IdIngrediente).Any(g => g.Count() > 1))
            return "Hay un ingrediente repetido: sumá las cantidades en una sola línea.";

        var ids = lineas.Select(l => l.IdIngrediente).ToList();
        if (await _context.Ingredientes.CountAsync(i => ids.Contains(i.IdIngrediente)) != ids.Count)
            return "Hay un ingrediente que no existe.";

        var porcionesBase = await _context.Recetas
            .Where(r => r.IdReceta == comanda.IdReceta).Select(r => r.PorcionesBase).FirstAsync();
        var factor = comanda.Porciones / (decimal)porcionesBase;
        var receta = await _context.IngredientesReceta
            .Where(i => i.IdReceta == comanda.IdReceta)
            .Select(i => new { i.IdIngrediente, i.CantBruta, Unidad = i.Unidad.Abreviatura })
            .ToListAsync();

        var modificaciones = new List<ModificacionCarrito>();
        var usadas = new HashSet<LineaForm>();
        foreach (var ingrediente in receta)
        {
            var linea = lineas.FirstOrDefault(l => l.IdOriginal == ingrediente.IdIngrediente && !usadas.Contains(l));
            if (linea is null)
            {
                modificaciones.Add(new ModificacionCarrito
                {
                    Tipo = TipoModificacion.Eliminacion, IdIngredienteOriginal = ingrediente.IdIngrediente
                });
                continue;
            }

            usadas.Add(linea);
            if (linea.IdIngrediente != ingrediente.IdIngrediente)
                modificaciones.Add(new ModificacionCarrito
                {
                    Tipo = TipoModificacion.Sustitucion,
                    IdIngredienteOriginal = ingrediente.IdIngrediente,
                    IdIngredienteReemplazo = linea.IdIngrediente,
                    Cantidad = linea.Cantidad
                });
            else if (linea.Cantidad != RedondeoCocina.Redondear(ingrediente.CantBruta * factor, ingrediente.Unidad))
                modificaciones.Add(new ModificacionCarrito
                {
                    Tipo = TipoModificacion.CambioDeCantidad,
                    IdIngredienteOriginal = ingrediente.IdIngrediente,
                    Cantidad = linea.Cantidad
                });
        }

        modificaciones.AddRange(lineas.Where(l => !usadas.Contains(l)).Select(l => new ModificacionCarrito
        {
            Tipo = TipoModificacion.Adicion, IdIngredienteReemplazo = l.IdIngrediente, Cantidad = l.Cantidad
        }));

        MarcarCambio(comanda);
        await _comandas.RehacerAsync(comanda, comanda.Porciones, modificaciones);
        return null;
    }

    public async Task<string?> CambiarRecetaAsync(int idComanda, int idRecetaNueva, string? motivo, string usuarioId)
    {
        var (comanda, error) = await EditableAsync(idComanda);
        if (comanda is null)
            return error;

        motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        if (motivo?.Length > 200)
            return "El motivo puede tener hasta 200 caracteres.";

        if (!await _context.Recetas.AnyAsync(r => r.IdReceta == idRecetaNueva && r.Activo))
            return "La receta no existe o está dada de baja.";

        var destino = await DelDia(comanda.Fecha).FirstOrDefaultAsync(c => c.IdReceta == idRecetaNueva);
        if (destino is { Quitada: false })
            return "Esa receta ya está en el día.";

        var plato = await _context.MenuItems
            .FirstOrDefaultAsync(m => m.Fecha == comanda.Fecha && m.IdReceta == comanda.IdReceta);
        var fila = plato?.Fila ?? await FilaDeAsync(comanda.IdReceta);
        var enElMenu = await _context.MenuItems.AnyAsync(m => m.Fecha == comanda.Fecha && m.IdReceta == idRecetaNueva);
        if (plato is not null)
        {
            if (enElMenu)
                _context.MenuItems.Remove(plato);
            else
                plato.IdReceta = idRecetaNueva;
        }

        Registrar(comanda.Fecha, fila, comanda.IdReceta, idRecetaNueva, motivo, usuarioId);
        Sacar(comanda);
        await _context.SaveChangesAsync();

        if (destino is null)
            return await CrearAsync(comanda.Fecha, [idRecetaNueva], usuarioId,
                comanda.Porciones, comanda.IdPersona, agregada: plato is null && !enElMenu);

        destino.Quitada = false;
        MarcarCambio(destino);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> QuitarAsync(int idComanda, string usuarioId)
    {
        var (comanda, error) = await EditableAsync(idComanda);
        if (comanda is null)
            return error;

        var plato = await _context.MenuItems
            .FirstOrDefaultAsync(m => m.Fecha == comanda.Fecha && m.IdReceta == comanda.IdReceta);

        // Lo que se había sumado a mano no estaba en el menú: no hay nada que avisar
        if (!comanda.Agregada)
            Registrar(comanda.Fecha, plato?.Fila ?? await FilaDeAsync(comanda.IdReceta),
                comanda.IdReceta, null, null, usuarioId);
        if (plato is not null)
            _context.MenuItems.Remove(plato);

        Sacar(comanda);
        await _context.SaveChangesAsync();
        return null;
    }

    private static void Sacar(Comanda comanda)
    {
        comanda.Quitada = true;
        MarcarCambio(comanda);
    }

    private void Registrar(DateOnly fecha, FilaMenu fila, int anterior, int? nueva, string? motivo, string usuarioId) =>
        _context.MenuCambios.Add(new MenuCambio
        {
            Fecha = fecha,
            Fila = fila,
            IdRecetaAnterior = anterior,
            IdRecetaNueva = nueva,
            Motivo = motivo,
            Registrado = _reloj.Ahora(),
            UsuarioId = usuarioId
        });

    // La fila de la planilla que le toca a una receta que no está cargada en el menú
    private async Task<FilaMenu> FilaDeAsync(int idReceta)
    {
        var sector = await _context.Recetas.Where(r => r.IdReceta == idReceta)
            .Select(r => r.Clasificacion.Nombre).FirstAsync();
        return sector switch
        {
            "Entrada" => FilaMenu.Entrada,
            "Guarnición" => FilaMenu.Guarnicion,
            "Opcional" => FilaMenu.Opcion,
            "Salsa" => FilaMenu.Salsa,
            "Parrilla" => FilaMenu.Parrilla,
            "Ensalada" => FilaMenu.Ensalada,
            "Postre" => FilaMenu.Postre,
            _ => FilaMenu.PlatoPrincipal
        };
    }

    public async Task<string?> AgregarAsync(DateOnly fecha, int idReceta, string usuarioId)
    {
        if (fecha < _reloj.Hoy())
            return YaPaso;

        var existente = await DelDia(fecha).FirstOrDefaultAsync(c => c.IdReceta == idReceta);
        if (existente is null)
            return await CrearAsync(fecha, [idReceta], usuarioId, agregada: true);
        if (!existente.Quitada)
            return "Esa receta ya está en el día.";

        existente.Quitada = false;
        existente.Agregada = true;
        MarcarCambio(existente);
        await _context.SaveChangesAsync();
        return null;
    }

    // ================= Impresión =================

    public async Task<Impresion> ImprimirAsync(DateOnly fecha, bool soloLoQueCambio, string usuario)
    {
        if (fecha < _reloj.Hoy())
            return new(null, YaPaso);

        var (estados, _) = await EstadosAsync(fecha, fecha);
        if (!estados.TryGetValue(fecha, out var dia))
            return new(null, "Ese día no tiene nada para imprimir.");

        var sectores = dia.Sectores
            .Where(s => !soloLoQueCambio || s.Value == EstadoImpresion.Cambio)
            .Select(s => s.Key)
            .ToHashSet();

        var filas = await DelDia(fecha).Include(c => c.Receta).ThenInclude(r => r.Clasificacion).ToListAsync();
        filas = filas.Where(f => sectores.Contains(f.Receta.IdClasificacion)).ToList();
        var activas = filas.Where(f => !f.Quitada)
            .OrderBy(f => NombresDeSector.OrdenEnComanda(f.Receta.Clasificacion.Nombre)).ThenBy(f => f.IdComanda)
            .ToList();

        // Lo que nunca se imprimió sale con la receta como está hoy
        foreach (var fila in activas.Where(f => f.Borrador && f.Estado == EstadoComanda.Pendiente))
            await _comandas.RehacerAsync(fila, fila.Porciones, await ModificacionesAsync(fila.IdComanda, 1));

        foreach (var fila in filas)
        {
            fila.Borrador = false;
            fila.Cambiada = false;
        }
        await _context.SaveChangesAsync();

        // Un sector al que se le sacó todo no tiene hoja nueva
        if (activas.Count == 0)
            return new(null, null);

        var cocina = new ComandaPdfViewModel { Fecha = fecha, Usuario = usuario };
        foreach (var fila in activas)
        {
            var detalle = (await _comandas.ObtenerDetalleAsync(fila.IdComanda))!;
            cocina.Secciones.Add(new SeccionComandaPdf
            {
                Receta = detalle.Receta,
                Codigo = detalle.Codigo,
                Sector = detalle.Clasificacion,
                Responsable = detalle.Responsable,
                Porciones = detalle.Porciones,
                Ingredientes = detalle.Ingredientes,
                Modificaciones = detalle.Modificaciones.Select(m => m.Descripcion).ToList(),
                Pasos = detalle.Pasos
            });
        }

        var ids = activas.Select(f => f.IdComanda).ToHashSet();
        var pendientes = (await _entregas.ObtenerPendientesAsync()).Pendientes
            .Where(c => ids.Contains(c.IdComanda)).ToList();

        var hojas = ComandaPdf.Documento(cocina);
        if (pendientes.Count > 0)
            hojas = Document.Merge(
                (Document)hojas, (Document)BodegaPdf.Documento(BodegaPdf.Armar(pendientes), _reloj.Ahora()));

        return new(hojas.GeneratePdf(), null);
    }
}
