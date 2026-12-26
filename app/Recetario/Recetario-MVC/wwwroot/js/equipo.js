// Equipo y Usuarios: cada credencial se da vuelta para editarla; solo una a la vez
(function () {
    var grilla = document.querySelector(".eq-grilla");
    if (!grilla) return;
    var alta = grilla.querySelector(".eq-alta");

    // Cerrar sin guardar deja la tarjeta como estaba
    function cerrar(card) {
        card.classList.remove("girada");
        card.querySelector(".eq-dorso").classList.remove("pregunta");
        card.querySelector(".eq-dorso form").reset();
        if (card === alta) alta.hidden = true;
    }

    function girar(card) {
        grilla.querySelectorAll(".eq-card.girada").forEach(function (otra) {
            if (otra !== card) cerrar(otra);
        });
        card.classList.add("girada");
    }

    document.querySelectorAll("[data-nueva]").forEach(function (boton) {
        boton.addEventListener("click", function () {
            alta.hidden = false;
            alta.offsetWidth; // para que la vuelta se vea al aparecer
            girar(alta);
            alta.scrollIntoView({ block: "nearest" });
        });
    });

    grilla.addEventListener("click", function (evento) {
        var boton = evento.target.closest("button");
        var card = boton && boton.closest(".eq-card");
        if (!card) return;
        var dorso = card.querySelector(".eq-dorso");

        if (boton.hasAttribute("data-editar")) girar(card);
        if (boton.hasAttribute("data-cancelar")) cerrar(card);
        if (boton.hasAttribute("data-borrar")) dorso.classList.add("pregunta");
        if (boton.hasAttribute("data-volver")) dorso.classList.remove("pregunta");
    });
})();
