// Inventario: el conteo en el grid, la card con la cuenta del ingrediente elegido y la ventana
// para finalizar. Todo se calcula acá; el servidor revisa de nuevo al confirmar.
(function () {
    const raiz = document.getElementById('inv');
    const form = document.getElementById('invForm');
    if (!raiz || !form) return;

    const filas = [...raiz.querySelectorAll('.inv-fila')];
    const card = document.getElementById('invCard');
    const boton = document.getElementById('invFinalizar');
    const velo = document.getElementById('invVelo');
    const deposito = raiz.dataset.deposito;
    const desde = raiz.dataset.desde;
    const TOLERANCIA = 0.00005;

    const formato = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 2 });
    const num = n => formato.format(Math.round(n * 100) / 100);
    const esc = t => String(t).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

    // Lo escrito, como número: acepta coma o punto. Vacío es sin contar; texto raro es inválido
    function leer(texto) {
        const t = texto.trim().replace(',', '.');
        if (t === '') return { vacio: true };
        const n = Number(t);
        return Number.isFinite(n) && n >= 0 ? { valor: n } : { invalido: true };
    }

    function estado(fila) {
        const entrada = fila.querySelector('.inv-campo input[type=text], .inv-campo input:not([type=hidden])');
        const lectura = leer(entrada.value);
        const stock = Number(fila.dataset.stock);
        if (lectura.vacio) return { tipo: 'sin', entrada };
        if (lectura.invalido) return { tipo: 'invalido', entrada };
        const dif = Math.round((lectura.valor - stock) * 10000) / 10000;
        if (Math.abs(dif) < TOLERANCIA) return { tipo: 'coincide', contado: lectura.valor, dif: 0, entrada };
        return { tipo: dif < 0 ? 'falta' : 'sobra', contado: lectura.valor, dif, entrada };
    }

    function etiqueta(e, unidad) {
        switch (e.tipo) {
            case 'coincide': return ['c', 'Coincide'];
            case 'falta': return ['f', 'Falta ' + num(Math.abs(e.dif)) + ' ' + unidad];
            case 'sobra': return ['o', 'Sobra ' + num(e.dif) + ' ' + unidad];
            case 'invalido': return ['i', 'Revisá el número'];
            default: return ['', '—'];
        }
    }

    function pintarFila(fila) {
        const e = estado(fila);
        const [clase, texto] = etiqueta(e, fila.dataset.unidad);
        const dif = fila.querySelector('.inv-dif');
        dif.className = 'inv-dif ' + clase;
        dif.textContent = texto;
        e.entrada.classList.toggle('c', e.tipo === 'coincide');
        e.entrada.classList.toggle('f', e.tipo === 'falta');
        e.entrada.classList.toggle('o', e.tipo === 'sobra');
        e.entrada.classList.toggle('i', e.tipo === 'invalido');
        fila.querySelector('.inv-campo').className = 'inv-campo ' +
            (e.tipo === 'coincide' ? 'c' : e.tipo === 'falta' ? 'f' : e.tipo === 'sobra' ? 'o' : e.tipo === 'invalido' ? 'i' : '');
        return e;
    }

    // ---------- la card ----------
    const TIPOS = { 1: ['Ingreso', 'e', '+'], 2: ['Salida', 's', '−'], 3: ['Ajuste', 'a', '='] };
    let elegida = null;

    function pintarCard(fila) {
        if (!fila) return;
        elegida = fila;
        filas.forEach(f => f.classList.toggle('elegida', f === fila));

        const e = estado(fila);
        const unidad = fila.dataset.unidad;
        const [clase, texto] = etiqueta(e, unidad);
        const caja = (titulo, valor, color) =>
            `<div class="inv-caja"><span>${titulo}</span><b class="${color || ''}">${valor}</b></div>`;
        const mov = JSON.parse(fila.dataset.mov || '[]');

        const lista = mov.length === 0
            ? '<div class="inv-sinmov">No hubo movimientos en este período.</div>'
            : mov.map(m => {
                const [nombre, k, signo] = TIPOS[m.t];
                return `<div class="inv-mov"><span>${m.f}</span><span>${nombre}</span>` +
                    `<b class="${k}">${signo}${num(m.c)} ${esc(unidad)}</b></div>`;
            }).join('');

        const contado = e.contado !== undefined ? num(e.contado) : '—';
        const diferencia = e.contado !== undefined
            ? (e.dif === 0 ? '0' : (e.dif < 0 ? '−' : '+') + num(Math.abs(e.dif))) : '—';
        const colorDif = e.tipo === 'falta' ? 'f' : e.tipo === 'sobra' ? 'o' : '';

        card.innerHTML =
            `<div class="inv-card-cab"><h2>${esc(fila.dataset.nombre)}</h2>` +
            (clase ? `<span class="inv-dif ${clase}">${esc(texto)}</span>` : '<span class="inv-dif">Sin contar</span>') + '</div>' +
            '<div class="inv-cajas">' +
            caja('Inicial', num(Number(fila.dataset.inicial))) +
            caja('Entró', Number(fila.dataset.entro) > 0 ? '+' + num(Number(fila.dataset.entro)) : '0', 'e') +
            caja('Salió', Number(fila.dataset.salio) > 0 ? '−' + num(Number(fila.dataset.salio)) : '0', 's') +
            caja('Stock', num(Number(fila.dataset.stock))) +
            '</div><div class="inv-cajas dos">' +
            `<div class="inv-caja cont"><span>Contado</span><b>${contado}</b></div>` +
            `<div class="inv-caja dif ${colorDif}"><span>Diferencia</span><b class="${colorDif}">${diferencia}</b></div>` +
            '</div>' +
            `<div class="inv-rot">Movimientos ${esc(desde)}</div><div class="inv-movs">${lista}</div>`;
    }

    // ---------- el conteo ----------
    function recalcular() {
        let contados = 0;
        filas.forEach(f => {
            const e = pintarFila(f);
            if (e.tipo !== 'sin' && e.tipo !== 'invalido') contados++;
        });
        document.getElementById('invContados').textContent = `${contados} de ${filas.length} contados`;
        document.getElementById('invPb').style.width = (filas.length ? contados / filas.length * 100 : 0) + '%';
        boton.disabled = contados === 0;
        pintarCard(elegida);
        return contados;
    }

    filas.forEach((fila, i) => {
        const entrada = fila.querySelector('.inv-campo input:not([type=hidden])');
        entrada.addEventListener('input', recalcular);
        entrada.addEventListener('focus', () => pintarCard(fila));
        fila.addEventListener('click', () => { pintarCard(fila); entrada.focus(); });

        // Para cargar de corrido desde la planilla de papel: Enter y las flechas pasan de uno a otro
        entrada.addEventListener('keydown', ev => {
            const salto = ev.key === 'Enter' || ev.key === 'ArrowDown' ? 1 : ev.key === 'ArrowUp' ? -1 : 0;
            if (!salto) return;
            ev.preventDefault();
            const destino = filas[i + salto];
            if (destino) destino.querySelector('.inv-campo input:not([type=hidden])').focus();
        });
    });

    // Cambiar de depósito descarta lo cargado: se avisa antes
    raiz.querySelectorAll('[data-cambiar]').forEach(a => a.addEventListener('click', ev => {
        const cargado = filas.some(f => estado(f).tipo !== 'sin');
        if (!cargado || a.classList.contains('on')) return;
        ev.preventDefault();
        preguntar({
            titulo: '¿Cambiar de depósito?', detalle: 'Lo que cargaste en este depósito se pierde.',
            si: 'Cambiar', icono: 'bi-box-seam-fill'
        }).then(si => { if (si) location.href = a.href; });
    }));

    // ---------- la ventana para finalizar ----------
    function abrirVentana() {
        const invalido = filas.find(f => estado(f).tipo === 'invalido');
        if (invalido) {
            invalido.querySelector('.inv-campo input:not([type=hidden])').focus();
            return;
        }

        const detalle = filas.map(f => ({ f, e: estado(f), unidad: f.dataset.unidad, nombre: f.dataset.nombre }));
        const cambian = detalle.filter(d => d.e.tipo === 'falta' || d.e.tipo === 'sobra');
        const coinciden = detalle.filter(d => d.e.tipo === 'coincide');
        const sinContar = detalle.filter(d => d.e.tipo === 'sin');

        const sub = document.getElementById('invVentanaSub');
        const confirmar = document.getElementById('invConfirmar');
        sub.textContent = cambian.length === 0
            ? 'Todo coincide con el sistema.'
            : cambian.length === 1 ? 'Se va a corregir 1 ingrediente.' : `Se van a corregir ${cambian.length} ingredientes.`;
        confirmar.textContent = cambian.length === 0 ? 'Cerrar inventario' : 'Confirmar inventario';

        document.getElementById('invVentanaLista').innerHTML = cambian.map(d => {
            const [clase, texto] = etiqueta(d.e, d.unidad);
            return `<div class="inv-vfila"><b>${esc(d.nombre)}</b>` +
                `<span class="antes">${num(Number(d.f.dataset.stock))} ${esc(d.unidad)}</span><span class="flecha">→</span>` +
                `<b class="ahora">${num(d.e.contado)} ${esc(d.unidad)}</b><span class="inv-dif ${clase}">${esc(texto)}</span></div>`;
        }).join('');

        const partes = [];
        if (cambian.length === 0) partes.push('No hay nada que corregir. Igual queda guardado que el inventario se hizo hoy.');
        else if (coinciden.length > 0) {
            const nombres = coinciden.map(d => d.nombre);
            partes.push(nombres.length <= 3
                ? `${unir(nombres)} ${nombres.length === 1 ? 'coincide' : 'coinciden'}.`
                : `${nombres.length} coinciden con el sistema.`);
        }
        const nota = document.getElementById('invVentanaNota');
        nota.className = 'inv-vnota' + (sinContar.length > 0 ? ' aviso' : '');
        if (sinContar.length > 0)
            partes.push(sinContar.length === 1
                ? 'Queda 1 sin contar: queda como está en el sistema.'
                : `Quedan ${sinContar.length} sin contar: quedan como están en el sistema.`);
        nota.textContent = partes.join(' ');
        nota.hidden = partes.length === 0;

        velo.hidden = false;
        confirmar.focus();
    }

    function unir(nombres) {
        return nombres.length === 1 ? nombres[0]
            : nombres.slice(0, -1).join(', ') + ' y ' + nombres[nombres.length - 1];
    }

    const cerrar = () => { velo.hidden = true; boton.focus(); };
    boton.addEventListener('click', abrirVentana);
    document.getElementById('invSeguir').addEventListener('click', cerrar);
    velo.addEventListener('click', ev => { if (ev.target === velo) cerrar(); });
    document.addEventListener('keydown', ev => { if (ev.key === 'Escape' && !velo.hidden) cerrar(); });
    document.getElementById('invConfirmar').addEventListener('click', () => {
        document.getElementById('invConfirmar').disabled = true;
        form.submit();
    });

    // No se envía el formulario con Enter: se confirma desde la ventana
    form.addEventListener('submit', ev => {
        const origen = ev.submitter;
        if (!origen || !origen.hasAttribute('formaction')) {
            if (velo.hidden) ev.preventDefault();
        }
    });

    pintarCard(filas[0]);
    recalcular();
})();
