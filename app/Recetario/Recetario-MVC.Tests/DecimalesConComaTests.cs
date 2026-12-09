using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using RecetarioMVC.Helpers;

namespace RecetarioMVC.Tests;

// En es-AR el punto es de miles, y .NET deja pasar "1.5" como 15: en una entrega eso descuenta
// diez veces más. El binder lo rechaza en lugar de adivinar.
public class DecimalesConComaTests
{
    private static async Task<ModelBindingContext> BindearAsync(string texto)
    {
        var cultura = new CultureInfo("es-AR");
        CultureInfo.CurrentCulture = cultura;

        var formulario = new FormCollection(new Dictionary<string, StringValues> { ["cantidad"] = texto });
        var contexto = DefaultModelBindingContext.CreateBindingContext(
            new Microsoft.AspNetCore.Mvc.ActionContext { HttpContext = new DefaultHttpContext() },
            new FormValueProvider(BindingSource.Form, formulario, cultura),
            new EmptyModelMetadataProvider().GetMetadataForType(typeof(decimal?)),
            bindingInfo: null,
            modelName: "cantidad");

        await new DecimalEsArModelBinder(NullLoggerFactory.Instance).BindModelAsync(contexto);
        return contexto;
    }

    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("12", 12)]
    [InlineData("0,625", 0.625)]
    [InlineData("1.500", 1500)]        // punto de miles
    [InlineData("1.500,25", 1500.25)]
    public async Task ConComa_SeLeeBien(string texto, double esperado)
    {
        var contexto = await BindearAsync(texto);

        Assert.Equal(0, contexto.ModelState.ErrorCount);   // la validación todavía no corrió
        Assert.Equal((decimal)esperado, contexto.Result.Model);
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("0.25")]
    [InlineData("1,5,0")]
    [InlineData("12.34")]
    [InlineData("dos")]
    public async Task ConPuntoDecimal_SeRechazaEnLugarDeLeerOtroNumero(string texto)
    {
        var contexto = await BindearAsync(texto);

        Assert.False(contexto.ModelState.IsValid);
        Assert.False(contexto.Result.IsModelSet);
        Assert.Equal(DecimalEsArModelBinder.Mensaje, Assert.Single(contexto.ModelState["cantidad"]!.Errors).ErrorMessage);
    }
}
