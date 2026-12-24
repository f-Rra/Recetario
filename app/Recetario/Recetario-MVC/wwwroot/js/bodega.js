// El celular del bodeguero: un ticket abierto, se tilda lo que sale o entra y se confirma.
(function () {
    const tickets = [...document.querySelectorAll('.bdg-ticket')];
    if (!tickets.length) return;

    const velo = document.getElementById('bdgVelo');
    const numero = texto => Number(String(texto).trim().replace(',', '.'));
    const lineas = t => [...t.querySelectorAll('li')];
    const tilde = li => li.querySelector('.bdg-tk');
    const campo = li => li.querySelector('.bdg-q input');
    const abierto = () => tickets.find(t => !t.hidden);
    const cerrado = t => !t.querySelector('.bdg-boton');
    // Lo tildado se guarda en el celular: pasar a la otra solapa o recargar no lo borra
    const clave = t => `bodega-${t.dataset.tipo}-${t.dataset.ticket}`;

    function guardar(t) {
        const estado = lineas(t).map(li => [li.dataset.ingrediente, li.dataset.pedido, campo(li).value, tilde(li).checked]);
        try { sessionStorage.setItem(clave(t), JSON.stringify(estado)); } catch { /* sin lugar: se sigue igual */ }
    }

    function recuperar(t) {
        let estado;
        try { estado = JSON.parse(sessionStorage.getItem(clave(t)) || '[]'); } catch { return; }
        const libres = lineas(t);
        estado.forEach(([ingrediente, pedido, valor, marcado]) => {
            // Si la cocina cambió el pedido, lo guardado ya no vale
            const i = libres.findIndex(li => li.dataset.ingrediente === ingrediente && li.dataset.pedido === pedido);
            if (i < 0) return;
            const [li] = libres.splice(i, 1);
            campo(li).value = valor;
            tilde(li).checked = marcado;
        });
    }

    function revisar(t) {
        if (cerrado(t)) return;
        const recibe = t.dataset.tipo === 'Recibir';
        const todas = lineas(t);
        // Dos renglones del mismo ingrediente salen del mismo stock
        const sale = {};
        todas.filter(li => tilde(li).checked).forEach(li => {
            sale[li.dataset.ingrediente] = (sale[li.dataset.ingrediente] || 0) + numero(campo(li).value);
        });

        let sinStock = false, ilegible = false;
        todas.forEach(li => {
            const valor = numero(campo(li).value);
            const stock = li.dataset.stock ? numero(li.dataset.stock) : null;
            const falta = stock !== null && (sale[li.dataset.ingrediente] ?? valor) > stock;
            const malo = tilde(li).checked && !(valor >= 0);
            const distinto = recibe && tilde(li).checked && valor !== numero(li.dataset.pedido);
            let nota = li.dataset.nota || '';
            if (falta) nota = `Hay ${li.dataset.stock} ${li.dataset.unidad}`;
            if (distinto) nota = `Esperado ${li.dataset.pedido} ${li.dataset.unidad}`;
            li.querySelector('small').textContent = nota;
            li.classList.toggle('mal', falta || distinto || malo);
            sinStock ||= falta && tilde(li).checked;
            ilegible ||= malo;
        });

        const marcadas = todas.filter(li => tilde(li).checked).length;
        const boton = t.querySelector('.bdg-boton');
        boton.textContent = `${boton.dataset.texto} · ${marcadas} de ${todas.length}`;
        boton.disabled = !marcadas || sinStock || ilegible;
        t.querySelector('footer p').hidden = !sinStock;
        const otra = document.querySelector(`[data-abrir="${t.dataset.ticket}"] i`);
        if (otra) otra.textContent = `${marcadas} de ${todas.length}`;
    }

    function abrir(id) {
        tickets.forEach(t => { t.hidden = t.dataset.ticket !== id; });
        document.querySelectorAll('[data-abrir]').forEach(b => { b.hidden = b.dataset.abrir === id; });
        const titulo = document.getElementById('bdgTitulo');
        if (abierto().dataset.tipo === 'Entregar') titulo.textContent = abierto().dataset.fecha;
        scrollTo(0, 0);
    }

    function confirmar(t) {
        const titulo = velo.querySelector('h3');
        const texto = velo.querySelector('p');
        const sin = lineas(t).filter(li => !tilde(li).checked);
        titulo.textContent = `${titulo.dataset.verbo} ${t.querySelector('h2').textContent}`;
        texto.textContent = sin.length ? `${texto.dataset.texto} ${texto.dataset.faltan}` : texto.dataset.texto;
        velo.querySelector('ul').replaceChildren(...sin.map(li => {
            const renglon = document.createElement('li');
            const nombre = document.createElement('span');
            const cantidad = document.createElement('b');
            nombre.textContent = tilde(li).getAttribute('aria-label');
            cantidad.textContent = `${li.dataset.pedido} ${li.dataset.unidad}`;
            renglon.append(nombre, cantidad);
            return renglon;
        }));
        velo.hidden = false;
    }

    tickets.forEach(t => {
        if (cerrado(t)) return;
        recuperar(t);
        t.addEventListener('submit', ev => ev.preventDefault());
        t.addEventListener('click', ev => {
            if (ev.target.closest('.bdg-boton')) { confirmar(t); return; }
            const li = ev.target.closest('li');
            if (!li || ev.target.closest('.bdg-q')) return;
            if (ev.target !== tilde(li)) tilde(li).checked = !tilde(li).checked;
            guardar(t);
            revisar(t);
        });
        t.addEventListener('focusin', ev => { if (ev.target.matches('.bdg-q input')) ev.target.select(); });
        t.addEventListener('keydown', ev => { if (ev.key === 'Enter' && ev.target.matches('.bdg-q input')) ev.target.blur(); });
        t.addEventListener('change', ev => {
            if (!ev.target.matches('.bdg-q input')) return;
            const li = ev.target.closest('li');
            ev.target.value = ev.target.value.trim() || '0';
            tilde(li).checked = numero(ev.target.value) !== 0;
            guardar(t);
            revisar(t);
        });
        revisar(t);
    });

    document.querySelectorAll('[data-abrir]').forEach(b => b.addEventListener('click', () => abrir(b.dataset.abrir)));

    velo.addEventListener('click', ev => {
        if (ev.target === velo || ev.target.closest('[data-no]')) { velo.hidden = true; return; }
        if (!ev.target.closest('[data-si]')) return;
        const t = abierto();
        ev.target.disabled = true;
        // Lo que no se tildó va en cero: no salió o no llegó
        lineas(t).filter(li => !tilde(li).checked).forEach(li => { campo(li).value = '0'; });
        t.submit();
    });
})();
