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

    // Cada minuto se vuelve a pedir la semana, salvo que haya una ventana abierta o la pestaña esté oculta
    setInterval(() => {
        const nuevo = document.getElementById('ingNuevoVelo');
        if (velo.hidden && (!nuevo || nuevo.hidden) && !document.hidden) location.reload();
    }, 60000);
})();

// Cargar ingreso: el papel en blanco en una ventana
(function () {
    const velo = document.getElementById('ingNuevoVelo');
    const form = document.getElementById('ingForm');
    if (!velo || !form) return;

    const proveedores = document.getElementById('ingProveedores');
    const renglones = document.getElementById('ingRenglones');
    const fecha = document.getElementById('Fecha');
    const ya = new Set((form.dataset.ya || '').split(',').filter(Boolean));

    const abrir = () => { velo.hidden = false; fecha.focus(); };
    const cerrar = () => { velo.hidden = true; };

    document.getElementById('ingNuevo').addEventListener('click', abrir);
    form.querySelectorAll('[data-cerrar-nuevo]').forEach(b => b.addEventListener('click', cerrar));
    velo.addEventListener('mousedown', ev => { if (ev.target === velo) cerrar(); });
    document.addEventListener('keydown', ev => { if (ev.key === 'Escape' && !velo.hidden) cerrar(); });

    // Una vez elegido el proveedor, los otros se esconden; "Cambiar proveedor" los vuelve a mostrar
    function marcarProveedor() {
        const elegido = proveedores.querySelector('input:checked');
        proveedores.querySelectorAll('.ing-proveedor').forEach(l => l.classList.toggle('on', l.contains(elegido)));
        proveedores.classList.toggle('elegido', !!elegido);
        avisarYa();
    }
    proveedores.addEventListener('change', marcarProveedor);
    document.getElementById('ingCambiarProveedor').addEventListener('click', () => proveedores.classList.remove('elegido'));

    // Avisa si ese día ya hay un ingreso del proveedor (solo de la semana que se está viendo)
    function avisarYa() {
        proveedores.querySelectorAll('.ing-proveedor').forEach(l => {
            const detalle = l.querySelector('small');
            const hay = ya.has(fecha.value + '|' + l.dataset.proveedor);
            detalle.textContent = hay ? 'Ya hay un ingreso ese día' : detalle.dataset.detalle;
            detalle.classList.toggle('ya', hay);
        });
    }
    fecha.addEventListener('change', avisarYa);

    // La fecha se lee escrita ("Jueves 24 de diciembre"); el campo del navegador queda encima, invisible
    const escrita = document.getElementById('ingFechaTexto');
    const enLetras = new Intl.DateTimeFormat('es-AR', { weekday: 'long', day: 'numeric', month: 'long' });
    function escribirFecha() {
        const texto = fecha.value ? enLetras.format(new Date(fecha.value + 'T00:00')).replace(',', '') : 'Elegí la fecha';
        escrita.textContent = texto.charAt(0).toUpperCase() + texto.slice(1);
    }
    fecha.addEventListener('input', escribirFecha);
    fecha.addEventListener('change', escribirFecha);
    fecha.addEventListener('click', () => { if (fecha.showPicker) fecha.showPicker(); });

    // Los renglones se numeran sin saltos: el modelo deja de leer en el primer hueco
    function renumerar() {
        [...renglones.children].forEach((fila, i) => {
            fila.querySelectorAll('select, input').forEach(c => { c.name = c.name.replace(/\[\d+\]/, '[' + i + ']'); });
        });
        let cargados = 0;
        renglones.querySelectorAll('select').forEach(s => { if (s.value) cargados++; });
        document.getElementById('ingTotal').textContent = cargados;
        document.getElementById('ingTotalTexto').textContent = cargados === 1 ? 'producto' : 'productos';
    }

    renglones.addEventListener('change', ev => {
        if (ev.target.tagName === 'SELECT') {
            const op = ev.target.selectedOptions[0];
            ev.target.closest('.ing-reng').querySelector('em').textContent = op ? (op.dataset.unidad || '') : '';
        }
        renumerar();
    });

    renglones.addEventListener('click', ev => {
        const quitar = ev.target.closest('.ing-quitar');
        if (!quitar) return;
        const fila = quitar.closest('.ing-reng');
        if (renglones.children.length > 1) {
            fila.remove();
        } else {
            fila.querySelectorAll('select, input').forEach(c => { c.value = ''; });
            fila.querySelector('em').textContent = '';
        }
        renumerar();
    });

    document.getElementById('ingAgregar').addEventListener('click', () => {
        const nuevo = renglones.lastElementChild.cloneNode(true);
        nuevo.querySelectorAll('select, input').forEach(c => { c.value = ''; });
        nuevo.querySelector('em').textContent = '';
        renglones.appendChild(nuevo);
        renumerar();
        nuevo.querySelector('select').focus();
    });

    escribirFecha();
    marcarProveedor();
    renumerar();
})();
