// Edición de receta: los pasos crecen con su texto y se avisa antes de perder
// lo que se corrigió y todavía no se guardó
(function () {
    const pasos = document.querySelectorAll(".red-paso textarea");
    const ajustar = (t) => {
        t.style.height = "auto";
        t.style.height = `${t.scrollHeight + t.offsetHeight - t.clientHeight}px`;
    };
    pasos.forEach((t) => {
        ajustar(t);
        t.addEventListener("input", () => ajustar(t));
    });
    window.addEventListener("resize", () => pasos.forEach(ajustar));

    const casilleros = [...document.querySelectorAll(".red-casillero")];
    const aviso = document.querySelector(".red-pendiente");
    const hayCambios = () => casilleros.some((c) => c.value !== c.defaultValue);

    casilleros.forEach((c) => c.addEventListener("input", () => { aviso.hidden = !hayCambios(); }));

    // Agregar, quitar y guardar los datos recargan la página
    document.querySelectorAll(".red form:not(#cambios)").forEach((formulario) => {
        let descartar = false;
        formulario.addEventListener("submit", (evento) => {
            if (descartar || !hayCambios()) return;
            evento.preventDefault();
            const boton = evento.submitter;
            preguntar({
                titulo: "¿Descartar los cambios?", detalle: "Hay cantidades o pasos sin guardar.",
                si: "Descartar", icono: "bi-pencil-fill"
            }).then((si) => {
                if (!si) return;
                descartar = true;
                formulario.requestSubmit(boton);
            });
        });
    });
})();
