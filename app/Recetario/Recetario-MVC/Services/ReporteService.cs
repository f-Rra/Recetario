using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Services;

public class ReporteService : IReporteService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _reloj;

    public ReporteService(ApplicationDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<ReporteViewModel> ObtenerAsync(TipoReporte tipo, DateOnly mes)
    {
        var hoy = _reloj.Hoy();
        var actual = new DateOnly(hoy.Year, hoy.Month, 1);
        var desde = new DateOnly(mes.Year, mes.Month, 1);
        if (desde > actual)
            desde = actual;

        var reporte = new ReporteViewModel { Tipo = tipo, Mes = desde, HaySiguiente = desde < actual };

        await (tipo switch
        {
            TipoReporte.Ingresos => IngresosAsync(reporte),
            TipoReporte.Sobrantes => SobrantesAsync(reporte),
            TipoReporte.Cambios => CambiosAsync(reporte),
            TipoReporte.Consumo => ConsumoAsync(reporte),
            _ => InventariosAsync(reporte)
        });

        return reporte;
    }

    private async Task InventariosAsync(ReporteViewModel reporte)
    {
        var (desde, hasta) = Limites(reporte.Mes);
        reporte.Columnas = ["Ingrediente", "Depósito", "Diferencia acumulada", "Inventarios con diferencia"];

        var detalles = await _context.InventariosDetalle.AsNoTracking()
            .Where(d => d.Inventario.Fecha >= desde && d.Inventario.Fecha < hasta)
            .Select(d => new
            {
                d.IdInventario,
                d.IdIngrediente,
                d.Ingrediente.Descripcion,
                d.Ingrediente.Deposito,
                Unidad = d.Unidad.Abreviatura,
                Diferencia = d.Contado - d.Sistema
            })
            .ToListAsync();

        if (detalles.Count == 0)
        {
            reporte.Vacio = $"No se hicieron inventarios en {NombreMes(reporte.Mes)}";
            return;
        }

        var conDiferencia = detalles
            .GroupBy(d => new { d.IdIngrediente, d.Descripcion, d.Deposito, d.Unidad })
            .Select(g => new
            {
                g.Key.Descripcion,
                g.Key.Deposito,
                g.Key.Unidad,
                Total = g.Sum(d => d.Diferencia),
                Veces = g.Count(d => d.Diferencia != 0),
                Contado = g.Count()
            })
            .Where(x => x.Veces > 0)
            .OrderByDescending(x => x.Veces)
            .ThenByDescending(x => (decimal)x.Veces / x.Contado)
            .ThenBy(x => x.Descripcion)
            .ToList();

        if (conDiferencia.Count == 0)
        {
            reporte.Vacio = $"Todo coincidió en los inventarios de {NombreMes(reporte.Mes)}";
            return;
        }

        var unSoloInventario = detalles.GroupBy(d => d.Deposito)
            .All(g => g.Select(d => d.IdInventario).Distinct().Count() == 1);
        // La tabla lista lo mismo que cuenta el número de arriba
        if (!unSoloInventario)
            conDiferencia = conDiferencia.Where(x => x.Veces >= 2).ToList();
        if (conDiferencia.Count == 0)
        {
            reporte.Vacio = $"Ningún ingrediente dio diferencia en 2 o más inventarios de {NombreMes(reporte.Mes)}";
            return;
        }

        var cuantos = conDiferencia.Count;
        reporte.Cifra = cuantos.ToString();
        reporte.Texto = (cuantos == 1 ? "ingrediente con diferencia" : "ingredientes con diferencia")
            + (unSoloInventario ? " en el inventario del mes" : " en 2 o más inventarios");

        var maximo = conDiferencia.Max(x => x.Veces);
        reporte.Filas = conDiferencia.Select(x => new FilaReporte(
            x.Descripcion,
            NombreDeposito.De(x.Deposito),
            ConSigno(x.Total, x.Unidad),
            Largo(x.Veces, maximo),
            $"{x.Veces} de {x.Contado}")).ToList();
    }

    private async Task IngresosAsync(ReporteViewModel reporte)
    {
        var (desde, hasta) = Limites(reporte.Mes);
        reporte.Columnas = ["Ingrediente", "Proveedor", "Pedido / recibido", "Diferencia"];

        var renglones = await _context.IngresosDetalle.AsNoTracking()
            .Where(d => d.Ingreso.FechaControl >= desde && d.Ingreso.FechaControl < hasta && d.CantidadRecibida != null)
            .Select(d => new
            {
                d.Ingrediente.Descripcion,
                d.Ingreso.Proveedor,
                Unidad = d.Unidad.Abreviatura,
                Esperada = d.CantidadEsperada,
                Recibida = d.CantidadRecibida!.Value
            })
            .ToListAsync();

        if (renglones.Count == 0)
        {
            reporte.Vacio = $"No se controlaron ingresos en {NombreMes(reporte.Mes)}";
            return;
        }

        // La barra es la parte del pedido que no coincidió: así se comparan kilos con litros
        var distintos = renglones
            .GroupBy(r => new { r.Descripcion, r.Proveedor, r.Unidad })
            .Select(g => new
            {
                g.Key.Descripcion,
                g.Key.Proveedor,
                g.Key.Unidad,
                Esperada = g.Sum(r => r.Esperada),
                Recibida = g.Sum(r => r.Recibida)
            })
            .Where(x => x.Recibida != x.Esperada)
            .Select(x => new { x, Parte = Math.Abs(x.Recibida - x.Esperada) / x.Esperada })
            .OrderByDescending(x => x.Parte)
            .ThenBy(x => x.x.Descripcion)
            .ToList();

        if (distintos.Count == 0)
        {
            reporte.Vacio = $"En {NombreMes(reporte.Mes)} llegó todo lo que se pidió";
            return;
        }

        reporte.Cifra = distintos.Count.ToString();
        reporte.Texto = distintos.Count == 1
            ? "ingrediente llegó distinto a lo pedido"
            : "ingredientes llegaron distinto a lo pedido";

        var maximo = distintos.Max(x => x.Parte);
        reporte.Filas = distintos.Select(d => new FilaReporte(
            d.x.Descripcion,
            NombreProveedor.De(d.x.Proveedor),
            $"{FormatoCantidad.Formatear(d.x.Esperada, d.x.Unidad)} / {FormatoCantidad.Formatear(d.x.Recibida, d.x.Unidad)}",
            Largo(d.Parte, maximo),
            ConSigno(d.x.Recibida - d.x.Esperada, d.x.Unidad))).ToList();
    }

    private async Task SobrantesAsync(ReporteViewModel reporte)
    {
        var desde = reporte.Mes;
        var hasta = desde.AddMonths(1);
        reporte.Columnas = ["Receta", "Veces", "Cocinadas / sobraron", "Sobrante"];

        var comandas = await _context.Comandas.AsNoTracking()
            .Where(c => c.Fecha >= desde && c.Fecha < hasta && !c.Borrador && c.PorcionesSobrantes != null)
            .Select(c => new { c.IdReceta, c.Receta.Nombre, c.Porciones, Sobraron = c.PorcionesSobrantes!.Value })
            .ToListAsync();

        var cocinadas = comandas.Sum(c => c.Porciones);
        if (cocinadas == 0)
        {
            reporte.Vacio = $"No se anotaron sobrantes en {NombreMes(reporte.Mes)}";
            return;
        }

        var recetas = comandas
            .GroupBy(c => new { c.IdReceta, c.Nombre })
            .Select(g => new
            {
                g.Key.Nombre,
                Veces = g.Count(),
                Cocinadas = g.Sum(c => c.Porciones),
                Sobraron = g.Sum(c => c.Sobraron)
            })
            .Where(x => x.Cocinadas > 0)
            .Select(x => new { x, Parte = (decimal)x.Sobraron / x.Cocinadas })
            .OrderByDescending(x => x.Parte)
            .ThenBy(x => x.x.Nombre)
            .ToList();

        reporte.Cifra = Porcentaje((decimal)comandas.Sum(c => c.Sobraron) / cocinadas);
        reporte.Texto = "de las porciones cocinadas sobraron";

        var maximo = recetas.Max(x => x.Parte);
        reporte.Filas = recetas.Select(r => new FilaReporte(
            r.x.Nombre,
            r.x.Veces.ToString(),
            $"{r.x.Cocinadas:N0} / {r.x.Sobraron:N0}",
            Largo(r.Parte, maximo),
            Porcentaje(r.Parte))).ToList();
    }

    private async Task CambiosAsync(ReporteViewModel reporte)
    {
        var desde = reporte.Mes;
        var hasta = desde.AddMonths(1);
        reporte.Columnas = ["Motivo", "Sector más afectado", "Último cambio", "Cambios"];

        var cambios = await _context.MenuCambios.AsNoTracking()
            .Where(c => c.Fecha >= desde && c.Fecha < hasta)
            .Select(c => new { c.Fecha, c.Fila, c.Motivo })
            .ToListAsync();

        if (cambios.Count == 0)
        {
            reporte.Vacio = $"No se cambió ningún plato en {NombreMes(reporte.Mes)}";
            return;
        }

        var motivos = cambios
            .GroupBy(c => (c.Motivo ?? string.Empty).Trim(), StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new
            {
                Motivo = g.Key.Length == 0 ? "Sin motivo anotado" : Mayuscula(g.Key),
                Fila = g.GroupBy(c => c.Fila).OrderByDescending(f => f.Count()).ThenBy(f => f.Key).First().Key,
                Ultimo = g.Max(c => c.Fecha),
                Cuantos = g.Count()
            })
            .OrderByDescending(x => x.Cuantos)
            .ThenByDescending(x => x.Ultimo)
            .ToList();

        reporte.Cifra = cambios.Count.ToString();
        reporte.Texto = cambios.Count == 1 ? "plato cambiado en el mes" : "platos cambiados en el mes";

        var maximo = motivos.Max(x => x.Cuantos);
        reporte.Filas = motivos.Select(m => new FilaReporte(
            m.Motivo,
            NombreFila.De(m.Fila),
            m.Ultimo.ToString("dd/MM"),
            Largo(m.Cuantos, maximo),
            m.Cuantos.ToString())).ToList();
    }

    private async Task ConsumoAsync(ReporteViewModel reporte)
    {
        var mes = NombreMes(reporte.Mes);
        var anterior = NombreMes(reporte.Mes.AddMonths(-1));
        reporte.Columnas = ["Ingrediente", Mayuscula(anterior), $"Contra {anterior}", $"Usado en {mes}"];

        var usado = await UsadoAsync(reporte.Mes);
        if (usado.Count == 0)
        {
            reporte.Vacio = $"No se usó mercadería en {mes}";
            return;
        }

        var antes = await UsadoAsync(reporte.Mes.AddMonths(-1));

        // Solo lo que se mide por peso se puede sumar en un total
        var kilos = usado.Where(u => u.Key.Unidad == "kg").Sum(u => u.Value);
        var kilosAntes = antes.Where(u => u.Key.Unidad == "kg").Sum(u => u.Value);

        if (kilos > 0)
        {
            reporte.Cifra = $"{FormatoCantidad.Numero(Math.Round(kilos))} kg";
            reporte.Texto = "usados en el mes de lo que se mide por peso";
            if (kilosAntes > 0)
            {
                var cambio = (kilos - kilosAntes) / kilosAntes;
                reporte.Texto += Math.Round(cambio * 100, MidpointRounding.AwayFromZero) == 0
                    ? $", igual que en {anterior}"
                    : $", {Porcentaje(Math.Abs(cambio))} {(cambio > 0 ? "más" : "menos")} que en {anterior}";
            }
        }
        else
        {
            reporte.Cifra = usado.Count.ToString();
            reporte.Texto = usado.Count == 1 ? "ingrediente usado en el mes" : "ingredientes usados en el mes";
        }

        // Cada barra se compara solo con las de su misma medida: kilos con kilos, litros con litros
        var maximos = usado.GroupBy(u => u.Key.Unidad).ToDictionary(g => g.Key, g => g.Max(u => u.Value));

        reporte.Filas = usado
            .OrderBy(u => u.Key.Unidad == "kg" ? 0 : u.Key.Unidad == "L" ? 1 : 2)
            .ThenByDescending(u => u.Value)
            .Select(u =>
            {
                var previo = antes.GetValueOrDefault(u.Key);
                return new FilaReporte(
                    u.Key.Nombre,
                    previo > 0 ? FormatoCantidad.Formatear(previo, u.Key.Unidad) : "—",
                    previo > 0 ? PorcentajeConSigno((u.Value - previo) / previo) : "—",
                    Largo(u.Value, maximos[u.Key.Unidad]),
                    FormatoCantidad.Formatear(u.Value, u.Key.Unidad));
            })
            .ToList();
    }

    /// <summary>Lo que salió del stock en el mes, con los gramos pasados a kilos y los ml a litros.</summary>
    private async Task<Dictionary<(string Nombre, string Unidad), decimal>> UsadoAsync(DateOnly mes)
    {
        var (desde, hasta) = Limites(mes);

        var salidas = await _context.MovimientosStock.AsNoTracking()
            .Where(m => m.Tipo == TipoMovimiento.Salida && m.Fecha >= desde && m.Fecha < hasta)
            .Select(m => new { m.Ingrediente.Descripcion, Unidad = m.Unidad.Abreviatura, m.Cantidad })
            .ToListAsync();

        return salidas
            .Select(s => s.Unidad switch
            {
                "g" => (s.Descripcion, Unidad: "kg", Cantidad: s.Cantidad / 1000),
                "ml" => (s.Descripcion, Unidad: "L", Cantidad: s.Cantidad / 1000),
                _ => (s.Descripcion, s.Unidad, s.Cantidad)
            })
            .GroupBy(s => (Nombre: s.Descripcion, s.Unidad))
            .ToDictionary(g => g.Key, g => g.Sum(s => s.Cantidad));
    }

    private static (DateTime Desde, DateTime Hasta) Limites(DateOnly mes)
    {
        var desde = mes.ToDateTime(TimeOnly.MinValue);
        return (desde, desde.AddMonths(1));
    }

    private static string NombreMes(DateOnly mes) =>
        CultureInfo.GetCultureInfo("es-AR").DateTimeFormat.GetMonthName(mes.Month);

    private static string Mayuscula(string texto) => char.ToUpper(texto[0]) + texto[1..];

    private static int Largo(decimal valor, decimal maximo) =>
        maximo == 0 ? 0 : (int)Math.Round(valor * 100 / maximo);

    private static string Porcentaje(decimal parte) =>
        $"{Math.Round(parte * 100, MidpointRounding.AwayFromZero):0} %";

    private static string PorcentajeConSigno(decimal parte)
    {
        var entero = Math.Round(parte * 100, MidpointRounding.AwayFromZero);
        return entero == 0 ? "0 %" : $"{(entero > 0 ? "+" : "−")}{Math.Abs(entero):0} %";
    }

    private static string ConSigno(decimal cantidad, string unidad) =>
        cantidad == 0
            ? FormatoCantidad.Formatear(0, unidad)
            : (cantidad > 0 ? "+" : "−") + FormatoCantidad.Formatear(Math.Abs(cantidad), unidad);
}
