using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace RecetarioMVC.Helpers;

/// <summary>
/// Los decimales se escriben con coma. Con la cultura es-AR el punto es separador de miles y .NET
/// lo acepta en cualquier lugar: "1.5" se leía como 15 y, en una entrega, descontaba diez veces
/// más. Acá el punto solo vale agrupando de a tres; lo demás es un error que se muestra.
/// </summary>
public partial class DecimalEsArModelBinder : IModelBinder
{
    public const string Mensaje = "Escribí el número con coma para los decimales (por ejemplo 1,5).";

    private readonly IModelBinder _binderDeSiempre;

    public DecimalEsArModelBinder(ILoggerFactory loggerFactory) =>
        _binderDeSiempre = new DecimalModelBinder(NumberStyles.Float | NumberStyles.AllowThousands, loggerFactory);

    [GeneratedRegex(@"^\s*-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?\s*$")]
    private static partial Regex Numero();

    public static bool EsValido(string texto) => Numero().IsMatch(texto);

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valor = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

        // Solo se revisa lo que viene escrito en es-AR (los formularios), no lo que llega en inglés
        // por la dirección
        if (valor != ValueProviderResult.None
            && valor.Culture.Equals(CultureInfo.CurrentCulture)
            && !string.IsNullOrWhiteSpace(valor.FirstValue)
            && !EsValido(valor.FirstValue))
        {
            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valor);
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, Mensaje);
            return Task.CompletedTask;
        }

        return _binderDeSiempre.BindModelAsync(bindingContext);
    }
}

public class DecimalEsArModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var tipo = context.Metadata.ModelType;
        if ((Nullable.GetUnderlyingType(tipo) ?? tipo) != typeof(decimal))
            return null;

        var loggerFactory = context.Services.GetRequiredService<ILoggerFactory>();
        return new DecimalEsArModelBinder(loggerFactory);
    }
}
