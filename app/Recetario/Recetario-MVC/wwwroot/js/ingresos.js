// Ingresos: el papel de cada ingreso en una ventana, y la pantalla se refresca sola cada minuto
// para mostrar lo que el bodeguero fue controlando.
(function () {
    const raiz = document.getElementById('ing');
    if (!raiz) return;

    const velo = document.getElementById('ingVelo');
    const cuerpo = document.getElementById('ingVentana');

    function abrir(id) {
        const papel = document.getElementById('ing-papel-' + id);
        if (!papel) return;
        cuerpo.innerHTML = papel.innerHTML;
        velo.hidden = false;
        document.getElementById('ingCerrar').focus();
    }

    const cerrar = () => { velo.hidden = true; };

    raiz.querySelectorAll('[data-ingreso]').forEach(el => {
        el.addEventListener('click', () => abrir(el.dataset.ingreso));
        el.addEventListener('keydown', ev => {
            if (ev.key === 'Enter' || ev.key === ' ') { ev.preventDefault(); abrir(el.dataset.ingreso); }
        });
    });

    document.getElementById('ingCerrar').addEventListener('click', cerrar);
    velo.addEventListener('click', ev => { if (ev.target === velo) cerrar(); });
    document.addEventListener('keydown', ev => { if (ev.key === 'Escape' && !velo.hidden) cerrar(); });

    // Eliminar pide confirmación; el formulario viene de la ventana, no de la página
    cuerpo.addEventListener('submit', ev => {
        const pregunta = ev.target.dataset.confirmar;
        if (pregunta && !confirm(pregunta)) ev.preventDefault();
    });

    // Cada minuto se vuelve a pedir la semana, salvo que haya una ventana abierta o la pestaña esté oculta
    setInterval(() => {
        if (velo.hidden && !document.hidden) location.reload();
    }, 60000);
})();
