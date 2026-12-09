// La aplicación trabaja en es-AR (1,5 es uno y medio), pero la validación del navegador viene
// en inglés: rechazaba "1,5" y dejaba pasar "1.5", que el servidor lee como 15
(function ($) {
    // Coma para los decimales; el punto solo como separador de miles (1.500)
    var numero = /^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$/;

    function aNumero(texto) {
        return Number(texto.replace(/\./g, "").replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || numero.test(value);
    };

    $.validator.methods.range = function (value, element, limites) {
        if (this.optional(element)) return true;
        var n = aNumero(value);
        return n >= Number(limites[0]) && n <= Number(limites[1]);
    };

    // El mensaje de ASP.NET está en inglés y nombra la propiedad. Se cambia antes de que
    // unobtrusive (que se carga después) lea los campos
    $("[data-val-number]").attr("data-val-number", "Escribí un número (decimales con coma).");
})(jQuery);
