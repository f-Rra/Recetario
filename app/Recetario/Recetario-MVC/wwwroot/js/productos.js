// Productos: el editor de cada artículo, los subrubros según el rubro y que las
// listas no vuelvan arriba al elegir otra cosa
(function () {
    document.querySelectorAll(".pro-articulo").forEach((caja) => {
        const editor = caja.querySelector(".pro-editor");
        const fila = caja.querySelector(".pro-art-fila, [data-editar]");
        const abrir = (si) => {
            editor.hidden = !si;
            fila.hidden = si;
        };
        caja.querySelector("[data-editar]").addEventListener("click", () => abrir(true));
        caja.querySelector("[data-cancelar]").addEventListener("click", () => {
            editor.reset();
            abrir(false);
        });
    });

    document.querySelectorAll("[data-rubro]").forEach((par) => {
        const [rubro, subrubro] = par.querySelectorAll("select");
        const filtrar = () => {
            subrubro.querySelectorAll("[data-de]").forEach((opcion) => {
                opcion.hidden = opcion.disabled = opcion.dataset.de !== rubro.value;
            });
            if (subrubro.selectedOptions[0].disabled) subrubro.value = "";
        };
        rubro.addEventListener("change", filtrar);
        filtrar();
    });

    document.querySelectorAll("[data-recordar]").forEach((lista) => {
        const clave = "productos-" + lista.dataset.recordar;
        lista.scrollTop = Number(sessionStorage.getItem(clave)) || 0;
        lista.addEventListener("click", () => sessionStorage.setItem(clave, lista.scrollTop));

        const elegido = lista.querySelector('[aria-current="true"]');
        // Se acomoda la lista sola: scrollIntoView movería también la página
        if (elegido) {
            const marco = lista.getBoundingClientRect(), caja = elegido.getBoundingClientRect();
            if (caja.top < marco.top) lista.scrollTop -= marco.top - caja.top;
            else if (caja.bottom > marco.bottom) lista.scrollTop += caja.bottom - marco.bottom;
        }
    });
})();
