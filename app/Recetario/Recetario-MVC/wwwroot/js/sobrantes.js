// Lo que sobró: elegir el plato en la tabla y anotarlo en su ticket
(function () {
    var filas = document.querySelectorAll(".sob-fila");
    var tickets = document.querySelectorAll(".sob-ticket");
    if (!filas.length) return;

    function campo(ticket) { return ticket.querySelector(".sob-numero input"); }

    // Ni negativos ni más de lo que se cocinó
    function acotar(input, valor) { input.value = Math.min(Number(input.max), Math.max(0, valor)); }

    // En el celular no se enfoca solo: abriría el teclado sin que lo pidan
    function enfocar(ticket) {
        var input = campo(ticket);
        if (input && window.matchMedia("(pointer: fine)").matches) input.select();
    }

    filas.forEach(function (fila) {
        fila.addEventListener("click", function () {
            filas.forEach(function (f) { f.classList.toggle("on", f === fila); });
            tickets.forEach(function (t) {
                t.hidden = t.dataset.ticket !== fila.dataset.comanda;
                if (t.hidden) return;
                enfocar(t);
                // En el celular el ticket queda debajo de la lista
                if (window.matchMedia("(max-width: 900px)").matches) t.scrollIntoView({ behavior: "smooth", block: "nearest" });
            });
        });
    });

    tickets.forEach(function (ticket) {
        var input = campo(ticket);
        if (!input) return;

        input.addEventListener("input", function () {
            if (input.value !== "") acotar(input, Math.floor(Number(input.value)));
        });
        ticket.querySelectorAll("[data-paso]").forEach(function (boton) {
            boton.addEventListener("click", function () {
                acotar(input, Number(input.value) + Number(boton.dataset.paso));
            });
        });
        // Anotar sin escribir nada es que no sobró
        ticket.addEventListener("submit", function () {
            if (input.value === "") input.value = "0";
        });
    });

    var elegida = document.querySelector(".sob-fila.on");
    if (elegida) elegida.scrollIntoView({ block: "nearest" });
    var abierto = document.querySelector(".sob-ticket:not([hidden])");
    if (abierto) enfocar(abierto);
})();
