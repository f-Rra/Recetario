using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class FaltantesService : IFaltantesService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public FaltantesService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    private sealed record Ingrediente(int Id, string Nombre, string Unidad);

    public async Task<FaltantesSemanaViewModel> CalcularAsync(DateOnly semana)
    {
        var lunes = semana.Lunes();
        var viernes = lunes.AddDays(4);
        var hoy = _reloj.Hoy();
        var resultado = new FaltantesSemanaViewModel { Lunes = lunes };

        var menu = await _context.MenuItems
            .Where(m => m.Fecha >= lunes && m.Fecha <= viernes && m.Fecha >= hoy && m.Receta.Activo)
            .Select(m => new
            {
                m.Fecha, m.IdReceta, m.Receta.Nombre, m.Receta.PorcionesBase,
                Ingredientes = m.Receta.Ingredientes.Select(i => new
                {
                    i.IdIngrediente, i.Ingrediente.Descripcion, i.CantBruta, Unidad = i.Unidad.Abreviatura
                }).ToList()
            })
            .ToListAsync();

        resultado.Platos = menu.Count;
        if (menu.Count == 0)
            return resultado;

        // Lo que ya está armado: una comanda pendiente todavía no descontó el stock, así que cuenta
        // con sus cantidades; una entregada ya salió, y contarla otra vez sería doble
        var armadas = await _context.Comandas
            .Where(c => c.Fecha >= lunes && c.Fecha <= viernes)
            .Select(c => new
            {
                c.Fecha, c.IdReceta, c.Estado,
                Ingredientes = c.Ingredientes.Select(i => new
                {
                    i.IdIngrediente, i.Ingrediente.Descripcion, i.Cantidad, Unidad = i.Unidad.Abreviatura
                }).ToList()
            })
            .ToListAsync();

        // Necesidad por día e ingrediente
        var necesidad = new Dictionary<(DateOnly, int), decimal>();
        var datos = new Dictionary<int, Ingrediente>();

        // Qué ingredientes usa cada plato, para saber después cuáles quedan sin mercadería
        var usos = new List<(DateOnly Fecha, int IdReceta, int IdIngrediente)>();

        void Sumar(DateOnly fecha, int idReceta, int id, string nombre, string unidad, decimal cantidad)
        {
            usos.Add((fecha, idReceta, id));
            datos[id] = new Ingrediente(id, nombre, unidad);
            necesidad[(fecha, id)] = necesidad.GetValueOrDefault((fecha, id)) + cantidad;
        }

        var ultimas = new Dictionary<DateOnly, Dictionary<int, UltimaVez>>();
        foreach (var dia in menu.GroupBy(m => m.Fecha))
            ultimas[dia.Key] = await _context.UltimasPorcionesAsync(dia.Select(m => m.IdReceta).ToList(), dia.Key);

        foreach (var plato in menu.OrderBy(m => m.Fecha).ThenBy(m => m.Nombre))
        {
            var armada = armadas.FirstOrDefault(c => c.Fecha == plato.Fecha && c.IdReceta == plato.IdReceta);
            if (armada is not null)
            {
                if (armada.Estado == EstadoComanda.Pendiente)
                    foreach (var i in armada.Ingredientes)
                        Sumar(plato.Fecha, plato.IdReceta, i.IdIngrediente, i.Descripcion, i.Unidad, i.Cantidad);
                continue;
            }

            // Sin una vez anterior parecida no se adivina: se avisa que ese plato no entró en la cuenta
            if (ultimas[plato.Fecha].GetValueOrDefault(plato.IdReceta) is not { MismoTipoDeDia: true } ultima)
            {
                resultado.SinCantidad.Add(new PlatoSinCantidad(plato.Fecha, plato.Nombre));
                continue;
            }

            var factor = ultima.Porciones / (decimal)plato.PorcionesBase;

            // La misma cantidad que se va a pedir al armar la comanda
            foreach (var i in plato.Ingredientes)
                Sumar(plato.Fecha, plato.IdReceta, i.IdIngrediente, i.Descripcion, i.Unidad,
                    RedondeoCocina.Redondear(i.CantBruta * factor, i.Unidad));
        }

        var ids = datos.Keys.ToList();
        var stockYProveedor = await _context.Ingredientes
            .Where(i => ids.Contains(i.IdIngrediente))
            .ToDictionaryAsync(i => i.IdIngrediente, i => new { i.StockActual, i.Proveedor });
        var stock = stockYProveedor.ToDictionary(i => i.Key, i => i.Value.StockActual);

        // Lo que se espera recibir y no se controló: entra a la mañana de su día (lo atrasado, hoy)
        var ingresos = (await _context.IngresosDetalle
                .Where(d => d.Ingreso.FechaControl == null && d.Ingreso.Fecha <= viernes && ids.Contains(d.IdIngrediente))
                .Select(d => new { d.Ingreso.Fecha, d.IdIngrediente, d.CantidadEsperada })
                .ToListAsync())
            .Select(d => (Fecha: d.Fecha < hoy ? hoy : d.Fecha, d.IdIngrediente, Cantidad: d.CantidadEsperada))
            .ToList();

        var dias = Enumerable.Range(0, 5).Select(i => lunes.AddDays(i)).Where(d => d >= hoy).ToList();

        var sinStock = new HashSet<(DateOnly, int)>();

        foreach (var id in ids)
        {
            var saldo = stock.GetValueOrDefault(id);
            decimal peor = 0;
            DateOnly? desde = null;

            foreach (var dia in dias)
            {
                saldo += ingresos.Where(i => i.IdIngrediente == id && i.Fecha == dia).Sum(i => i.Cantidad);
                saldo -= necesidad.GetValueOrDefault((dia, id));

                if (saldo < 0)
                {
                    sinStock.Add((dia, id));
                    desde ??= dia;
                    peor = Math.Max(peor, -saldo);
                }
            }

            if (desde is not DateOnly primero)
                continue;

            var cubre = ingresos
                .Where(i => i.IdIngrediente == id && i.Fecha >= primero)
                .OrderBy(i => i.Fecha)
                .Select(i => new IngresoQueLoCubre(i.Fecha, i.Cantidad))
                .FirstOrDefault();

            // Sin ingreso cargado, lo habitual del proveedor: es la mejor pista de cuándo llega
            EntregaHabitual? habitual = null;
            if (cubre is null && stockYProveedor[id].Proveedor is Proveedor proveedor
                && NombreProveedor.ProximaEntrega(proveedor, primero) is DateOnly entrega)
                habitual = new EntregaHabitual(proveedor, entrega);

            resultado.Faltantes.Add(new FaltanteDeSemana
            {
                Ingrediente = datos[id].Nombre,
                Unidad = datos[id].Unidad,
                Falta = peor,
                Desde = primero,
                Ingreso = cubre,
                Habitual = habitual
            });
        }

        resultado.Afectados = usos
            .Where(u => sinStock.Contains((u.Fecha, u.IdIngrediente)))
            .Select(u => (u.Fecha, u.IdReceta))
            .ToHashSet();
        resultado.Faltantes = resultado.Faltantes.OrderBy(f => f.Desde).ThenBy(f => f.Ingrediente).ToList();
        return resultado;
    }
}
