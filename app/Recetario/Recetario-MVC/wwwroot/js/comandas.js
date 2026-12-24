// Comandas: sectores plegables, el ticket de la receta elegida y sus ventanas.
(function () {
    const raiz = document.getElementById('cmd');
    if (!raiz) return;

    const tickets = [...raiz.querySelectorAll('.cmd-ticket')];
    const filas = [...raiz.querySelectorAll('.cmd-fila')];
    const sectores = [...raiz.querySelectorAll('.cmd-sector')];
    const actual = () => tickets.find(t => !t.hidden);

    function elegir(idReceta) {
        tickets.forEach(t => { t.hidden = t.dataset.ticket !== idReceta; });
        filas.forEach(f => f.classList.toggle('on', f.dataset.receta === idReceta));
        // Queda en la dirección: al volver de guardar (o recargar) se abre la misma
        const url = new URL(location.href);
        url.searchParams.set('fecha', raiz.dataset.fecha);
        url.searchParams.set('receta', idReceta);
        history.replaceState(null, '', url);
    }

    filas.forEach(f => f.addEventListener('click', () => elegir(f.dataset.receta)));

    sectores.forEach(s => s.querySelector('.cmd-sector-cab').addEventListener('click', () => {
        const abrir = !s.classList.contains('abierto');
        sectores.forEach(o => {
            o.classList.toggle('abierto', o === s && abrir);
            o.querySelector('.cmd-sector-cab').setAttribute('aria-expanded', String(o === s && abrir));
        });
        const primera = s.querySelector('.cmd-fila');
        if (abrir && primera) elegir(primera.dataset.receta);
    }));

    // El aviso de faltantes lleva a la primera receta que no alcanza
    document.getElementById('cmdFalta')?.addEventListener('click', () => {
        const ticket = tickets.find(t => t.querySelector('.cmd-lineas li.mal'));
        if (!ticket) return;
        elegir(ticket.dataset.ticket);
        const fila = filas.find(f => f.dataset.receta === ticket.dataset.ticket);
        sectores.forEach(s => s.classList.toggle('abierto', s.contains(fila)));
    });

    // Porciones: − y + de a 10 (se guarda al dejar de tocar); escribiendo, con Enter o al salir
    raiz.querySelectorAll('.cmd-porciones form').forEach(form => {
        const campo = form.querySelector('[name=porciones]');
        const inicial = campo.value;
        let espera;
        const ajustar = () => { campo.style.width = (campo.value.length + 0.6) + 'ch'; };
        const guardar = () => { clearTimeout(espera); if (campo.value !== inicial) form.submit(); };
        ajustar();
        form.querySelectorAll('[data-paso]').forEach(b => b.addEventListener('click', () => {
            campo.value = Math.max(10, (parseInt(campo.value, 10) || 0) + Number(b.dataset.paso));
            ajustar();
            clearTimeout(espera);
            espera = setTimeout(guardar, 700);
        }));
        campo.addEventListener('input', ajustar);
        campo.addEventListener('focus', () => campo.select());
        campo.addEventListener('change', guardar);
    });

    raiz.querySelectorAll('.cmd-resp select').forEach(s => s.addEventListener('change', () => s.form.submit()));

    // ---------- Ventanas ----------
    const velos = [...raiz.querySelectorAll('.cmd-velo')];
    const cerrar = () => velos.forEach(v => { v.hidden = true; });

    velos.forEach(v => v.addEventListener('mousedown', ev => { if (ev.target === v) cerrar(); }));
    raiz.querySelectorAll('[data-cerrar]').forEach(b => b.addEventListener('click', cerrar));
    document.addEventListener('keydown', ev => { if (ev.key === 'Escape') cerrar(); });

    const renglones = raiz.querySelector('.cmd-renglones');
    const molde = document.getElementById('cmdRenglon');

    function renumerar() {
        [...renglones.children].forEach((r, i) => {
            r.querySelector('select').name = `lineas[${i}].IdIngrediente`;
            r.querySelector('label input').name = `lineas[${i}].Cantidad`;
            r.querySelector('input[type=hidden]').name = `lineas[${i}].IdOriginal`;
        });
    }

    function renglon(linea) {
        const r = molde.content.firstElementChild.cloneNode(true);
        const select = r.querySelector('select');
        const campo = r.querySelector('label input');
        const unidad = r.querySelector('label small');
        const ajustar = () => { campo.style.width = (campo.value.length + 1) + 'ch'; };
        if (linea) {
            select.value = String(linea.id);
            campo.value = linea.cantidad;
            r.querySelector('input[type=hidden]').value = linea.original ?? '';
        } else {
            // El primero que todavía no está: repetido no se puede guardar
            const puestos = [...renglones.querySelectorAll('select')].map(s => s.value);
            select.value = [...select.options].find(o => !puestos.includes(o.value))?.value ?? '';
        }
        // El ingrediente que ya estaba conserva la unidad de la receta; otro, la suya
        const marcarUnidad = () => {
            unidad.textContent = linea && select.value === String(linea.id)
                ? linea.unidad : select.selectedOptions[0]?.dataset.unidad ?? '';
        };
        marcarUnidad();
        ajustar();
        select.addEventListener('change', marcarUnidad);
        campo.addEventListener('input', ajustar);
        r.querySelector('.cmd-borrar').addEventListener('click', () => { r.remove(); renumerar(); });
        renglones.appendChild(r);
        renumerar();
        return r;
    }

    raiz.querySelector('.cmd-sumar')?.addEventListener('click', () => renglon(null).querySelector('select').focus());

    function abrir(cual, boton) {
        const ticket = actual();
        let velo;

        if (cual === 'modificar') {
            velo = velos.find(v => v.dataset.ventana === 'modificar');
            renglones.textContent = '';
            JSON.parse(ticket.dataset.lineas).forEach(renglon);
        } else if (cual === 'cambiar' || cual === 'agregar') {
            const sector = cual === 'agregar' ? boton.dataset.sector : ticket.dataset.sector;
            velo = velos.find(v => v.dataset.ventana === 'elegir' && v.dataset.sector === sector);
            const form = velo.querySelector('form');
            const cambia = cual === 'cambiar';
            form.action = cambia ? form.dataset.cambiar : form.dataset.agregar;
            form.querySelector('h3').textContent = cambia ? 'Cambiar receta' : 'Agregar receta';
            form.querySelector('p').textContent = cambia
                ? `Reemplaza «${ticket.dataset.nombre}» y queda anotado en los cambios del menú.`
                : 'Se suma a ese día.';
            form.querySelector('.cmd-motivo').hidden = !cambia;
        } else {
            velo = velos.find(v => v.dataset.ventana === cual);
        }

        if (!velo) return;
        if (ticket && cual !== 'agregar' && cual !== 'imprimir') {
            velo.querySelectorAll('[data-nombre]').forEach(e => { e.textContent = ticket.dataset.nombre; });
            const id = velo.querySelector('[name=id]');
            if (id) id.value = ticket.dataset.comanda;
            const receta = velo.querySelector('[name=receta]');
            if (receta) receta.value = ticket.dataset.ticket;
        }
        velo.hidden = false;
        velo.querySelector('select, .cmd-opciones button, .cmd-botones button')?.focus();
    }

    raiz.querySelectorAll('[data-abrir]').forEach(b => b.addEventListener('click', () => abrir(b.dataset.abrir, b)));

    document.getElementById('cmdPdf')?.click();
})();
