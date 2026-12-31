// Visor de comprobantes: elige una persona, avanza entre hojas e imprime una o todas.
(() => {
    const visor = document.querySelector('[data-cp-visor]');
    if (!visor) return;
    const hojas = [...visor.querySelectorAll('.cp-hoja')], personas = [...visor.querySelectorAll('[data-cp-ver]')];
    const posicion = visor.querySelector('[data-cp-posicion]'), buscar = visor.querySelector('[data-cp-buscar]'), cuenta = visor.querySelector('[data-cp-cuenta]');
    const titulo = document.title;
    const normal = t => t.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('es');
    const visibles = () => personas.filter(p => !p.hidden);
    const actual = () => hojas.find(h => !h.hidden) ?? hojas[0];
    function mostrar(id, enfocar) {
        hojas.forEach(h => { h.hidden = h.id !== 'cp-' + id; });
        personas.forEach(p => p.setAttribute('aria-pressed', String(p.dataset.cpVer === String(id))));
        ubicar();
        const p = personas.find(x => x.dataset.cpVer === String(id));
        if (enfocar) p?.scrollIntoView({ block: 'nearest' });
    }
    function ubicar() {
        if (!posicion) return;
        const lista = visibles(), i = lista.findIndex(p => p.getAttribute('aria-pressed') === 'true');
        posicion.textContent = lista.length ? `${i + 1} de ${lista.length}` : 'Sin resultados';
        visor.querySelectorAll('[data-cp-paso]').forEach(b => { b.disabled = !lista[i + Number(b.dataset.cpPaso)]; });
    }
    buscar?.addEventListener('input', () => {
        const partes = normal(buscar.value.trim()).split(/\s+/);
        personas.forEach(p => { const t = normal(p.querySelector('span').textContent); p.hidden = !partes.every(x => t.includes(x)); });
        const lista = visibles();
        cuenta.textContent = lista.length === 1 ? '1 colaborador' : `${lista.length} colaboradores`;
        if (lista.length && !lista.some(p => p.getAttribute('aria-pressed') === 'true')) mostrar(lista[0].dataset.cpVer); else ubicar();
    });
    visor.addEventListener('click', e => {
        const ver = e.target.closest('[data-cp-ver]'), paso = e.target.closest('[data-cp-paso]'), imprimir = e.target.closest('[data-cp-imprimir]');
        if (ver) mostrar(ver.dataset.cpVer);
        if (paso) {
            const lista = visibles(), i = lista.findIndex(p => p.getAttribute('aria-pressed') === 'true'), p = lista[i + Number(paso.dataset.cpPaso)];
            if (p) mostrar(p.dataset.cpVer, true);
        }
        if (imprimir) {
            const todos = imprimir.dataset.cpImprimir === 'todos';
            visor.classList.toggle('imprime-todos', todos);
            visor.classList.toggle('dos-por-hoja', todos && visor.querySelector('[data-cp-hojas]')?.value === '2');
            // El título de la página es el nombre que propone el navegador para el PDF.
            document.title = todos ? titulo : 'Comprobante ' + actual().dataset.cpNombre;
            window.print();
        }
    });
    window.addEventListener('afterprint', () => { visor.classList.remove('imprime-todos', 'dos-por-hoja'); document.title = titulo; });
    ubicar();
})();
