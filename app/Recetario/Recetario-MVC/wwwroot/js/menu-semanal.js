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

    var ventana = document.getElementById("sem-ventana");
    var contenido = ventana.querySelector(".modal-content");

    document.addEventListener("click", function (e) {
        var boton = e.target.closest("[data-ventana]");
        if (!boton) return;

        fetch(boton.dataset.ventana).then(function (r) {
            // Con la sesión vencida llega la pantalla de ingreso: se recarga en vez de meterla en la ventana
            if (r.redirected) return location.reload();
            if (!r.ok) throw new Error(r.status);
            return r.text().then(function (html) {
                contenido.innerHTML = html;
                bootstrap.Modal.getOrCreateInstance(ventana).show();
            });
        }).catch(function () {
            // El plato ya no está o no hay conexión: la semana recargada muestra lo que hay
            location.reload();
        });
    });

    // Cambiar un plato: el elegido aparece en "Entra" y recién ahí se puede confirmar
    ventana.addEventListener("change", function (e) {
        if (e.target.name !== "idRecetaNueva") return;
        var elegida = e.target.value !== "";
        var nombre = contenido.querySelector("[data-entra]");
        nombre.textContent = elegida ? e.target.options[e.target.selectedIndex].text : "Elegí abajo";
        nombre.parentElement.classList.toggle("listo", elegida);
        contenido.querySelector("[data-cambiar]").disabled = !elegida;
    });

    ventana.addEventListener("click", function (e) {
        if (!e.target.closest("[data-copiar]")) return;
        var texto = contenido.querySelector("[data-texto]");
        var aviso = contenido.querySelector("[data-copiado]");

        function avisar(copiado) {
            aviso.textContent = copiado
                ? "Copiado: ya podés pegarlo en el mensaje."
                : "No se pudo copiar. Seleccioná la lista y copiala a mano.";
            aviso.className = "small " + (copiado ? "text-success" : "text-danger");
        }

        // Sin permiso del navegador (o sin https): se copia seleccionando el texto
        function aMano() {
            texto.select();
            avisar(document.execCommand("copy"));
        }

        if (!navigator.clipboard) return aMano();
        navigator.clipboard.writeText(texto.value).then(function () { avisar(true); }, aMano);
    });

    document.querySelector("[data-imprimir]").addEventListener("click", function () { window.print(); });
})();
