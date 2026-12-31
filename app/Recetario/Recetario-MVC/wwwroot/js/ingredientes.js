// Ingredientes: solapas de depósito, proveedores según el depósito elegido y
// botones de más y menos del stock mínimo
(function () {
    const solapas = document.querySelectorAll(".igr-depositos button");
    solapas.forEach((solapa) => solapa.addEventListener("click", () => {
        solapas.forEach((otra) => {
            otra.setAttribute("aria-selected", otra === solapa ? "true" : "false");
            document.getElementById(otra.dataset.ver).hidden = otra !== solapa;
        });
    }));

    document.querySelectorAll(".igr-campos").forEach((campos) => {
        campos.querySelectorAll("[data-deposito]").forEach((radio) => radio.addEventListener("change", () => {
            campos.querySelectorAll("[data-proveedor-de]").forEach((opcion) => {
                opcion.hidden = opcion.dataset.proveedorDe !== radio.value;
                // El proveedor del otro depósito no puede quedar elegido
                if (opcion.hidden && opcion.querySelector("input").checked)
                    campos.querySelector("[data-sin-proveedor]").checked = true;
            });
        }));

        campos.querySelectorAll("[data-paso]").forEach((boton) => boton.addEventListener("click", () => {
            const input = boton.parentElement.querySelector("input");
            const actual = Number(input.value.trim().replace(",", ".")) || 0;
            const nuevo = Math.max(0, Math.round((actual + Number(boton.dataset.paso)) * 10000) / 10000);
            input.value = String(nuevo).replace(".", ",");
        }));
    });
})();
