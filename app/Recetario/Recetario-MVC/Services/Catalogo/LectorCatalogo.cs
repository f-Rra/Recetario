using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace RecetarioMVC.Services.Catalogo;

/// <summary>
/// Lee el catálogo desde un Excel (la hoja "Completar") o un CSV separado por punto y coma.
/// Las columnas se buscan por su título, así que pueden estar en cualquier orden.
/// </summary>
public static class LectorCatalogo
{
    private const string Hoja = "Completar";

    public static List<FilaCatalogo> Leer(string ruta)
    {
        // FileShare.ReadWrite: el archivo se puede importar aunque siga abierto en Excel
        using var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return ruta.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            ? LeerExcel(archivo)
            : LeerCsv(new StreamReader(archivo, Encoding.UTF8).ReadToEnd());
    }

    public static List<FilaCatalogo> LeerExcel(Stream archivo)
    {
        using var libro = new XLWorkbook(archivo);
        var hoja = libro.TryGetWorksheet(Hoja, out var completar) ? completar : libro.Worksheet(1);
        var ultimaColumna = hoja.LastColumnUsed()?.ColumnNumber() ?? 0;
        var ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 0;

        string Texto(int fila, int columna)
        {
            var celda = hoja.Cell(fila, columna);
            // Las fórmulas (la columna Estado) no hacen falta y no se calculan
            return celda.HasFormula ? "" : celda.Value.ToString(CultureInfo.InvariantCulture);
        }

        return Armar(Enumerable.Range(1, ultimaFila)
            .Select(f => Enumerable.Range(1, ultimaColumna).Select(c => Texto(f, c)).ToList()));
    }

    public static List<FilaCatalogo> LeerCsv(string texto)
    {
        var filas = new List<List<string>>();
        var fila = new List<string>();
        var campo = new StringBuilder();
        var entreComillas = false;

        void CerrarCampo() { fila.Add(campo.ToString()); campo.Clear(); }
        void CerrarFila() { CerrarCampo(); filas.Add(fila); fila = []; }

        texto = texto.TrimStart('\uFEFF');
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (entreComillas)
            {
                if (c != '"') campo.Append(c);
                else if (i + 1 < texto.Length && texto[i + 1] == '"') { campo.Append('"'); i++; }
                else entreComillas = false;
            }
            // Una comilla en el medio de un texto (pulgadas) es una letra más
            else if (c == '"' && campo.Length == 0) entreComillas = true;
            else if (c == ';') CerrarCampo();
            else if (c == '\n') CerrarFila();
            else if (c != '\r') campo.Append(c);
        }
        if (campo.Length > 0 || fila.Count > 0)
            CerrarFila();

        return Armar(filas);
    }

    private static List<FilaCatalogo> Armar(IEnumerable<List<string>> filas)
    {
        var todas = filas.ToList();
        if (todas.Count == 0)
            throw new InvalidDataException("El catálogo está vacío.");

        var columnas = todas[0].Select((titulo, i) => (titulo: titulo.Trim(), i))
            .Where(c => c.titulo.Length > 0)
            .ToDictionary(c => c.titulo, c => c.i, StringComparer.OrdinalIgnoreCase);

        foreach (var obligatoria in new[] { "Rubro", "Subrubro", "Ingrediente" })
            if (!columnas.ContainsKey(obligatoria))
                throw new InvalidDataException($"Falta la columna \"{obligatoria}\".");

        var resultado = new List<FilaCatalogo>();
        for (var n = 1; n < todas.Count; n++)
        {
            var valores = todas[n];
            string Valor(string titulo) =>
                columnas.TryGetValue(titulo, out var i) && i < valores.Count ? valores[i].Trim() : "";

            if (valores.All(string.IsNullOrWhiteSpace))
                continue;

            resultado.Add(new FilaCatalogo(
                n + 1, Valor("Rubro"), Valor("Subrubro"), Valor("Ingrediente"), Valor("Como sale en Polaris"),
                Valor("Detalle y presentación"), Valor("Marca"), Valor("¿Se sigue comprando?"),
                Valor("¿En qué lo contás?"), Valor("¿Cuántos trae?"), Valor("¿De cuánto es cada uno?"), Valor("Medida")));
        }
        return resultado;
    }
}
