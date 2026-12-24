using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ComandaService : IComandaService
{
    private const int ComandasPorPagina = 25;

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public ComandaService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    /// <summary>Ingrediente de una receta ya resuelto contra la base.</summary>
    private sealed record IngredienteBase(
        int IdIngrediente, string Nombre, decimal CantBruta, int IdUnidad, string Unidad);

    /// <summary>Ingrediente que realmente se cocina: receta escalada + modificaciones.</summary>
    private sealed record IngredienteEfectivo(
        int IdIngrediente, string Nombre, decimal Cantidad, int IdUnidad, string Unidad);

    /// <summary>Ingrediente que entra por una modificación, no por la receta.</summary>
    private sealed record IngredienteExterno(
        int IdIngrediente, string Descripcion, int IdUnidad, string Unidad);

    public async Task<CarritoItem?> ObtenerParaCarritoAsync(int idReceta)
    {
        return await _context.Recetas
            .Where(r => r.IdReceta == idReceta && r.Activo)
            .Select(r => new CarritoItem
            {
                IdReceta = r.IdReceta,
                Nombre = r.Nombre,
                Clasificacion = r.Clasificacion.Nombre,
                IdClasificacion = r.IdClasificacion,
                PorcionesBase = r.PorcionesBase
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Un responsable por receta: el que eligió el cocinero, o el de su sector. Las recetas sin responsable
    /// propio (ej. decoraciones) heredan el de la primera que sí lo tenga,
    /// misma regla que el ucDashboardCocina original.
    /// </summary>
    private async Task<Dictionary<int, Persona>> ResolverPersonasAsync(CarritoComanda carrito)
    {
        var resultado = new Dictionary<int, Persona>();
        if (carrito.EstaVacio)
            return resultado;

        var sectores = carrito.Items.Select(i => i.IdClasificacion).Distinct().ToList();
        var personas = await _context.Personas
            .Include(p => p.Sectores)
            .Where(p => p.Sectores.Any(s => sectores.Contains(s.IdClasificacion)))
            .OrderBy(p => p.IdPersona)
            .ToListAsync();

        // De cada sector, la primera persona cargada que lo cubre
        var porSector = new Dictionary<int, Persona>();
        foreach (var persona in personas)
            foreach (var sector in persona.Sectores)
                porSector.TryAdd(sector.IdClasificacion, persona);

        // Los que el cocinero eligió a mano (si esa persona ya no existe, se ignora y vale el sector)
        var elegidos = carrito.Items.Where(i => i.IdPersonaElegida.HasValue)
            .Select(i => i.IdPersonaElegida!.Value).Distinct().ToList();
        var personasElegidas = await _context.Personas
            .Where(p => elegidos.Contains(p.IdPersona))
            .ToDictionaryAsync(p => p.IdPersona);

        Persona? principal = null;
        foreach (var item in carrito.Items)
        {
            if (item.IdPersonaElegida is int idElegida && personasElegidas.TryGetValue(idElegida, out var elegida))
            {
                resultado[item.IdReceta] = elegida;
                principal ??= elegida;
            }
            else if (porSector.TryGetValue(item.IdClasificacion, out var propio))
            {
                resultado[item.IdReceta] = propio;
                principal ??= propio;
            }
        }

        if (principal is null)
            return resultado;

        foreach (var item in carrito.Items.Where(i => !resultado.ContainsKey(i.IdReceta)))
            resultado[item.IdReceta] = principal;

        return resultado;
    }

    // ================= Generación =================

    public async Task<ResultadoGeneracion> GenerarAsync(CarritoComanda carrito, string usuarioId, bool borrador = false)
    {
        var resultado = new ResultadoGeneracion();

        if (carrito.EstaVacio)
        {
            resultado.Error = "La comanda está vacía: agregá al menos una receta.";
            return resultado;
        }

        var hoy = _reloj.Hoy();
        var fecha = carrito.Fecha ?? hoy.ProximoDiaHabil();
        if (fecha < hoy)
        {
            resultado.Error = "La fecha de la comanda no puede ser anterior a hoy.";
            return resultado;
        }

        await CompletarPorcionesAsync(carrito, fecha);
        var sinPorciones = carrito.Items.Where(i => i.PorcionesDe is not > 0).Select(i => i.Nombre).ToList();
        if (sinPorciones.Count > 0)
        {
            resultado.Error = $"Indicá las porciones de: {string.Join(", ", sinPorciones)}.";
            return resultado;
        }

        var responsables = await ResolverPersonasAsync(carrito);
        if (responsables.Count < carrito.Items.Count)
        {
            resultado.Error = "No hay responsable de cocina para el sector de alguna receta. " +
                              "Cargá responsables o sumá una receta con responsable asignado.";
            return resultado;
        }

        var ingredientesPorReceta = await CalcularEfectivosPorRecetaAsync(carrito);

        // No se mira el stock: la comanda queda pendiente y el stock se controla y se
        // descuenta cuando se entrega la mercadería (ver EntregaService)
        await GenerarEnTransaccionAsync(carrito, fecha, usuarioId, borrador, responsables, ingredientesPorReceta, resultado);

        if (resultado.Ok)
            await CompletarSeccionesAsync(resultado.Secciones, carrito);

        return resultado;
    }

    /// <summary>
    /// Registra una comanda por receta, todas o ninguna. Nacen pendientes: no tocan el stock.
    /// </summary>
    private async Task GenerarEnTransaccionAsync(
        CarritoComanda carrito,
        DateOnly fecha,
        string usuarioId,
        bool borrador,
        Dictionary<int, Persona> responsables,
        Dictionary<int, List<IngredienteEfectivo>> ingredientesPorReceta,
        ResultadoGeneracion resultado)
    {
        var estrategia = _context.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            // Cada vuelta arranca limpia: lo que dejó un intento anterior no sirve
            resultado.IdsComandas.Clear();
            resultado.Secciones.Clear();

            await using var transaccion = await _context.Database.BeginTransactionAsync();

            // El procedimiento de cada receta, tal como está ahora: se copia a la comanda
            var idsRecetas = carrito.Items.Select(i => i.IdReceta).ToList();
            var pasosPorReceta = (await _context.Procedimientos
                    .Where(p => idsRecetas.Contains(p.IdReceta))
                    .OrderBy(p => p.NroPaso)
                    .Select(p => new { p.IdReceta, p.NroPaso, p.Descripcion })
                    .ToListAsync())
                .ToLookup(p => p.IdReceta);

            foreach (var item in carrito.Items)
            {
                var efectivos = ingredientesPorReceta[item.IdReceta];

                var comanda = new Comanda
                {
                    IdReceta = item.IdReceta,
                    Fecha = fecha,
                    Porciones = item.PorcionesDe!.Value,
                    UsuarioId = usuarioId,
                    Borrador = borrador,
                    IdPersona = responsables[item.IdReceta].IdPersona
                };
                _context.Comandas.Add(comanda);
                await _context.SaveChangesAsync();

                await PersistirModificacionesAsync(comanda.IdComanda, item, comanda.Porciones);

                foreach (var paso in pasosPorReceta[item.IdReceta])
                {
                    _context.PasosComanda.Add(new PasoComanda
                    {
                        IdComanda = comanda.IdComanda,
                        NroPaso = paso.NroPaso,
                        Descripcion = paso.Descripcion
                    });
                }

                // Lo que se va a cocinar, con las modificaciones ya aplicadas. El detalle, la
                // reimpresión y la entrega leen de acá, no de la receta, que puede cambiar después
                foreach (var ing in efectivos)
                {
                    _context.IngredientesComanda.Add(new IngredienteComanda
                    {
                        IdComanda = comanda.IdComanda,
                        IdIngrediente = ing.IdIngrediente,
                        Cantidad = ing.Cantidad,
                        IdUnidad = ing.IdUnidad
                    });
                }

                await _context.SaveChangesAsync();
                resultado.IdsComandas.Add(comanda.IdComanda);

                resultado.Secciones.Add(new SeccionComandaPdf
                {
                    Receta = item.Nombre,
                    Sector = item.Clasificacion,
                    Responsable = responsables[item.IdReceta].Nombre + " " + responsables[item.IdReceta].Apellido,
                    Porciones = comanda.Porciones,
                    Ingredientes = efectivos
                        .Select(e => new IngredienteEscaladoItem
                        {
                            IdIngrediente = e.IdIngrediente,
                            Ingrediente = e.Nombre,
                            Cantidad = e.Cantidad,
                            Unidad = e.Unidad
                        })
                        .ToList(),
                    Modificaciones = item.Modificaciones.Select(m => m.Descripcion).ToList()
                });
            }

            await transaccion.CommitAsync();
        });
    }

    /// <summary>Códigos y procedimiento de cada receta, para el PDF.</summary>
    private async Task CompletarSeccionesAsync(List<SeccionComandaPdf> secciones, CarritoComanda carrito)
    {
        var ids = carrito.Items.Select(i => i.IdReceta).ToList();

        var codigos = await _context.Recetas
            .Where(r => ids.Contains(r.IdReceta))
            .ToDictionaryAsync(r => r.IdReceta, r => r.Codigo);

        var pasos = await _context.Procedimientos
            .Where(p => ids.Contains(p.IdReceta))
            .OrderBy(p => p.NroPaso)
            .Select(p => new { p.IdReceta, p.NroPaso, p.Descripcion })
            .ToListAsync();

        for (var i = 0; i < secciones.Count; i++)
        {
            var idReceta = carrito.Items[i].IdReceta;
            secciones[i].Codigo = codigos.GetValueOrDefault(idReceta, string.Empty);
            secciones[i].Pasos = pasos
                .Where(p => p.IdReceta == idReceta)
                .Select(p => new PasoItem { NroPaso = p.NroPaso, Descripcion = p.Descripcion })
                .ToList();
        }
    }

    private async Task PersistirModificacionesAsync(int idComanda, CarritoItem item, int porciones)
    {
        if (item.Modificaciones.Count == 0)
            return;

        var baseIngredientes = await ObtenerIngredientesBaseAsync(item.IdReceta);
        var factor = porciones / (decimal)item.PorcionesBase;
        var reemplazos = await ObtenerIngredientesDeModificacionesAsync(item);

        foreach (var mod in item.Modificaciones)
        {
            var original = mod.IdIngredienteOriginal is int idO
                ? baseIngredientes.FirstOrDefault(b => b.IdIngrediente == idO)
                : null;

            var reemplazo = mod.IdIngredienteReemplazo is int idR && reemplazos.TryGetValue(idR, out var r)
                ? r
                : null;

            // La modificación se guarda en la unidad del ingrediente que entra
            var idUnidad = reemplazo?.IdUnidad ?? original?.IdUnidad;
            if (idUnidad is null)
                continue;

            var cantidad = ResolverCantidad(mod, original, factor, reemplazo?.Unidad);
            if (cantidad <= 0)
                continue;

            _context.Modificaciones.Add(new Modificacion
            {
                IdComanda = idComanda,
                Tipo = mod.Tipo,
                IdIngredienteOriginal = mod.IdIngredienteOriginal,
                IdIngredienteReemplazo = mod.IdIngredienteReemplazo,
                Cantidad = cantidad,
                IdUnidad = idUnidad.Value
            });
        }
    }

    /// <summary>
    /// Cantidad de una modificación: la explícita si el cocinero la ingresó
    /// (adición) o, si no, la que el ingrediente original tiene en la receta
    /// escalada, convertida a la unidad del reemplazo si hace falta.
    /// </summary>
    private static decimal ResolverCantidad(
        ModificacionCarrito mod, IngredienteBase? original, decimal factor, string? unidadDestino)
    {
        if (mod.Cantidad is decimal explicita)
            return RedondeoCocina.Redondear(explicita, unidadDestino ?? original?.Unidad ?? string.Empty);

        if (original is null)
            return 0m;

        var escalada = original.CantBruta * factor;

        var enDestino = unidadDestino is null
            ? escalada
            : Unidades.Convertir(escalada, original.Unidad, unidadDestino) ?? escalada;

        // La modificación guarda lo mismo que se descontó del stock
        return RedondeoCocina.Redondear(enDestino, unidadDestino ?? original.Unidad);
    }

    /// <summary>Ingredientes que entran por una modificación (reemplazos y agregados).</summary>
    private async Task<Dictionary<int, IngredienteExterno>> ObtenerIngredientesDeModificacionesAsync(
        params CarritoItem[] items)
    {
        var ids = items
            .SelectMany(i => i.Modificaciones)
            .Where(m => m.IdIngredienteReemplazo.HasValue)
            .Select(m => m.IdIngredienteReemplazo!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return new Dictionary<int, IngredienteExterno>();

        return await _context.Ingredientes
            .Where(i => ids.Contains(i.IdIngrediente))
            .Select(i => new IngredienteExterno(
                i.IdIngrediente, i.Descripcion, i.IdUnidad, i.Unidad.Abreviatura))
            .ToDictionaryAsync(i => i.IdIngrediente);
    }

    private Task<List<IngredienteBase>> ObtenerIngredientesBaseAsync(int idReceta)
    {
        return _context.IngredientesReceta
            .Where(ir => ir.IdReceta == idReceta)
            .Select(ir => new IngredienteBase(
                ir.IdIngrediente,
                ir.Ingrediente.Descripcion,
                ir.CantBruta,
                ir.IdUnidad,
                ir.Unidad.Abreviatura))
            .ToListAsync();
    }

    /// <summary>
    /// Lo que realmente se cocina por receta: la receta escalada a los
    /// porciones con las modificaciones aplicadas. Es a la vez lo que se
    /// descuenta de stock y lo que sale impreso en la comanda.
    /// </summary>
    private async Task<Dictionary<int, List<IngredienteEfectivo>>> CalcularEfectivosPorRecetaAsync(
        CarritoComanda carrito)
    {
        var resultado = new Dictionary<int, List<IngredienteEfectivo>>();

        // Ingredientes que aparecen solo por modificaciones (reemplazos y agregados)
        var extras = await ObtenerIngredientesDeModificacionesAsync(carrito.Items.ToArray());

        foreach (var item in carrito.Items)
        {
            var baseIngredientes = await ObtenerIngredientesBaseAsync(item.IdReceta);
            var factor = item.PorcionesDe!.Value / (decimal)item.PorcionesBase;
            var efectivos = new List<IngredienteEfectivo>();

            foreach (var ing in baseIngredientes)
            {
                // Lo que sale del depósito: redondeado a una medida usable
                var cantidad = RedondeoCocina.Redondear(ing.CantBruta * factor, ing.Unidad);
                var mod = item.Modificaciones.FirstOrDefault(m =>
                    m.IdIngredienteOriginal == ing.IdIngrediente &&
                    m.Tipo != TipoModificacion.Adicion);

                if (mod is null)
                {
                    efectivos.Add(new IngredienteEfectivo(
                        ing.IdIngrediente, ing.Nombre, cantidad, ing.IdUnidad, ing.Unidad));
                    continue;
                }

                if (mod.Tipo == TipoModificacion.CambioDeCantidad)
                {
                    efectivos.Add(new IngredienteEfectivo(
                        ing.IdIngrediente, ing.Nombre,
                        RedondeoCocina.Redondear(mod.Cantidad ?? cantidad, ing.Unidad), ing.IdUnidad, ing.Unidad));
                    continue;
                }

                // Eliminación: el ingrediente no se usa ni se descuenta.
                // Sustitución: en su lugar entra el reemplazo con la misma cantidad,
                // convertida si se mide en otra unidad de la misma familia.
                if (mod.Tipo == TipoModificacion.Sustitucion &&
                    mod.IdIngredienteReemplazo is int idR &&
                    extras.TryGetValue(idR, out var reemplazo))
                {
                    var cantidadReemplazo = RedondeoCocina.Redondear(
                        mod.Cantidad ?? Unidades.Convertir(cantidad, ing.Unidad, reemplazo.Unidad) ?? cantidad,
                        reemplazo.Unidad);

                    efectivos.Add(new IngredienteEfectivo(
                        reemplazo.IdIngrediente,
                        reemplazo.Descripcion,
                        cantidadReemplazo,
                        reemplazo.IdUnidad,
                        reemplazo.Unidad));
                }
            }

            foreach (var mod in item.Modificaciones.Where(m => m.Tipo == TipoModificacion.Adicion))
            {
                if (mod.IdIngredienteReemplazo is int idR &&
                    extras.TryGetValue(idR, out var agregado) &&
                    mod.Cantidad is decimal cantidad && cantidad > 0)
                {
                    efectivos.Add(new IngredienteEfectivo(
                        agregado.IdIngrediente,
                        agregado.Descripcion,
                        RedondeoCocina.Redondear(cantidad, agregado.Unidad),
                        agregado.IdUnidad,
                        agregado.Unidad));
                }
            }

            resultado[item.IdReceta] = efectivos;
        }

        return resultado;
    }

    public async Task RehacerAsync(Comanda comanda, int porciones, List<ModificacionCarrito> modificaciones)
    {
        // La receta puede estar dada de baja: la comanda ya la tiene y se sigue cocinando
        var receta = await _context.Recetas
            .Where(r => r.IdReceta == comanda.IdReceta)
            .Select(r => new { r.PorcionesBase })
            .FirstAsync();

        var item = new CarritoItem
        {
            IdReceta = comanda.IdReceta,
            PorcionesBase = receta.PorcionesBase,
            Porciones = porciones,
            Modificaciones = modificaciones
        };
        var efectivos = (await CalcularEfectivosPorRecetaAsync(new CarritoComanda { Items = [item] }))[comanda.IdReceta];

        var id = comanda.IdComanda;
        _context.IngredientesComanda.RemoveRange(
            await _context.IngredientesComanda.Where(i => i.IdComanda == id).ToListAsync());
        _context.Modificaciones.RemoveRange(
            await _context.Modificaciones.Where(m => m.IdComanda == id).ToListAsync());
        _context.PasosComanda.RemoveRange(
            await _context.PasosComanda.Where(p => p.IdComanda == id).ToListAsync());

        comanda.Porciones = porciones;

        foreach (var ing in efectivos)
            _context.IngredientesComanda.Add(new IngredienteComanda
            {
                IdComanda = id, IdIngrediente = ing.IdIngrediente, Cantidad = ing.Cantidad, IdUnidad = ing.IdUnidad
            });

        await PersistirModificacionesAsync(id, item, porciones);

        var pasos = await _context.Procedimientos
            .Where(p => p.IdReceta == comanda.IdReceta)
            .OrderBy(p => p.NroPaso)
            .ToListAsync();
        foreach (var paso in pasos)
            _context.PasosComanda.Add(new PasoComanda { IdComanda = id, NroPaso = paso.NroPaso, Descripcion = paso.Descripcion });

        await _context.SaveChangesAsync();
    }

    public async Task CompletarPorcionesAsync(CarritoComanda carrito, DateOnly fecha)
    {
        var ultimas = await _context.UltimasPorcionesAsync(carrito.Items.Select(i => i.IdReceta).ToList(), fecha);
        foreach (var item in carrito.Items)
            item.UltimaVez = ultimas.GetValueOrDefault(item.IdReceta);
    }

    public async Task<ComandaDetalleViewModel?> ObtenerDetalleAsync(int idComanda)
    {
        var comanda = await _context.Comandas
            .Where(c => c.IdComanda == idComanda)
            .Select(c => new ComandaDetalleViewModel
            {
                IdComanda = c.IdComanda,
                Fecha = c.Fecha,
                IdReceta = c.IdReceta,
                Receta = c.Receta.Nombre,
                Codigo = c.Receta.Codigo,
                Clasificacion = c.Receta.Clasificacion.Nombre,
                Porciones = c.Porciones,
                PorcionesBase = c.Receta.PorcionesBase,
                Estado = c.Estado,
                Responsable = c.Persona.Nombre + " " + c.Persona.Apellido,
                Usuario = c.Usuario.Nombre + " " + c.Usuario.Apellido
            })
            .FirstOrDefaultAsync();

        if (comanda is null)
            return null;

        // Lo que se guardó al generarla, en el mismo orden en que salió impreso
        comanda.Ingredientes = await _context.IngredientesComanda
            .Where(ic => ic.IdComanda == idComanda)
            .OrderBy(ic => ic.IdIngredienteComanda)
            .Select(ic => new IngredienteEscaladoItem
            {
                IdIngredienteComanda = ic.IdIngredienteComanda,
                IdIngrediente = ic.IdIngrediente,
                Ingrediente = ic.Ingrediente.Descripcion,
                Cantidad = ic.Cantidad,
                CantidadEntregada = ic.CantidadEntregada,
                TamanoEnvase = ic.Ingrediente.TamanoEnvase,
                Unidad = ic.Unidad.Abreviatura
            })
            .ToListAsync();

        // El procedimiento también es el guardado al generarla, no el que tenga hoy la receta
        comanda.Pasos = await _context.PasosComanda
            .Where(p => p.IdComanda == idComanda)
            .OrderBy(p => p.NroPaso)
            .Select(p => new PasoItem
            {
                NroPaso = p.NroPaso,
                Descripcion = p.Descripcion
            })
            .ToListAsync();

        comanda.Modificaciones = await _context.Modificaciones
            .Where(m => m.IdComanda == idComanda)
            .OrderBy(m => m.IdModificacion)
            .Select(m => new ModificacionItem
            {
                Tipo = m.Tipo,
                IngredienteOriginal = m.IngredienteOriginal!.Descripcion,
                IngredienteReemplazo = m.IngredienteReemplazo!.Descripcion,
                Cantidad = m.Cantidad,
                Unidad = m.Unidad.Abreviatura
            })
            .ToListAsync();

        return comanda;
    }
}
