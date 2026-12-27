// La pregunta antes de perder algo. Reemplaza al cartel del navegador (confirm).
// Se usa con preguntar({ titulo, detalle, si, icono }).then(...) o, en un formulario,
// con data-preguntar="título", data-detalle, data-si y data-icono.
(function () {
    "use strict";

    var dialogo = document.getElementById("pregunta");
    if (!dialogo) return;

    window.preguntar = function (p) {
        document.getElementById("preguntaTitulo").textContent = p.titulo;
        document.getElementById("preguntaDetalle").textContent = p.detalle || "";
        dialogo.querySelector(".pregunta-si").textContent = p.si;
        dialogo.querySelector(".pregunta-icono").className = "bi pregunta-icono " + (p.icono || "bi-question-lg");
        dialogo.returnValue = "";
        dialogo.showModal();
        return new Promise(function (resolver) {
            dialogo.addEventListener("close", function () { resolver(dialogo.returnValue === "si"); }, { once: true });
        });
    };

    // Tocar lo oscuro cancela
    dialogo.addEventListener("click", function (e) { if (e.target === dialogo) dialogo.close("no"); });
    // Escape cierra solo la pregunta, no la ventana que la abrió
    dialogo.addEventListener("keydown", function (e) { if (e.key === "Escape") e.stopPropagation(); });

    var confirmado = new WeakSet();

    document.addEventListener("submit", function (e) {
        var form = e.target, datos = form.dataset;
        if (!datos.preguntar || confirmado.has(form)) return;
        e.preventDefault();
        window.preguntar({ titulo: datos.preguntar, detalle: datos.detalle, si: datos.si, icono: datos.icono })
            .then(function (si) {
                if (!si) return;
                confirmado.add(form);
                form.requestSubmit();
            });
    });
})();
