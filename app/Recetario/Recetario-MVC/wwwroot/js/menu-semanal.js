// El menú semanal: las pestañas, el día elegido y el formulario de sumar una receta
(function () {
    "use strict";

    // Qué sectores se ofrecen en las filas de elaboradas (el número de fila es el de FilaMenu)
    var sectoresDeFila = { "8": ["Ensalada"], "9": ["Postre", "Decoración"] };

    var pestanas = document.querySelectorAll("[data-parte]");

    function mostrar(parte) {
        pestanas.forEach(function (b) {
            b.setAttribute("aria-selected", b.dataset.parte === parte ? "true" : "false");
        });
        document.querySelectorAll("[data-grilla]").forEach(function (g) {
            g.hidden = g.dataset.grilla !== parte;
        });
    }

    function elegir(fecha) {
        if (!document.querySelector('[data-dia="' + fecha + '"]')) return;
        document.querySelectorAll("[data-grilla]").forEach(function (g) {
            g.querySelectorAll(".sem-dias > [data-dia]").forEach(function (c, columna) {
                c.classList.toggle("elegido", c.dataset.dia === fecha);
                if (c.dataset.dia === fecha) g.style.setProperty("--columna", columna);
            });
        });
    }

    pestanas.forEach(function (b) {
        b.addEventListener("click", function () {
            mostrar(b.dataset.parte);
            sessionStorage.setItem("menu.parte", b.dataset.parte);
        });
    });

    document.querySelectorAll(".sem-dia").forEach(function (b) {
        b.addEventListener("click", function () {
            var fecha = b.closest("[data-dia]").dataset.dia;
            elegir(fecha);
            sessionStorage.setItem("menu.dia", fecha);
        });
    });

    // Al volver de sumar o quitar un plato se sigue en la misma pestaña y el mismo día
    var parte = sessionStorage.getItem("menu.parte");
    if (parte) mostrar(parte);
    var dia = sessionStorage.getItem("menu.dia");
    if (dia) elegir(dia);

    var modal = document.getElementById("sem-agregar");
    var lista = modal.querySelector("select");
    var grupos = Array.prototype.slice.call(lista.querySelectorAll("optgroup"));

    modal.addEventListener("show.bs.modal", function (e) {
        var origen = e.relatedTarget.dataset;
        var sectores = sectoresDeFila[origen.fila];
        modal.querySelector("[name=fecha]").value = origen.fecha;
        modal.querySelector("[name=fila]").value = origen.fila;

        grupos.forEach(function (g) { g.remove(); });
        grupos
            .filter(function (g) { return !sectores || sectores.indexOf(g.label) >= 0; })
            .forEach(function (g) { lista.appendChild(g); });
        lista.value = "";
    });

    document.querySelector("[data-imprimir]").addEventListener("click", function () { window.print(); });
})();
