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
        formulario.addEventListener("submit", (evento) => {
            if (hayCambios() && !confirm("Hay cantidades o pasos sin guardar. ¿Seguir y descartarlos?"))
                evento.preventDefault();
        });
    });
})();
