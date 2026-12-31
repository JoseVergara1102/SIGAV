(() => {
const prepared = new WeakSet();
// Vuelve a la pestaña indicada en la dirección (#panel-provisiones) después de contabilizar.
window.addEventListener('load', () => {
    if (!/^#panel-[a-z]+$/.test(location.hash)) return;
    const tab = document.querySelector(`[data-bs-target="${location.hash}"]`);
    if (tab && window.bootstrap) window.bootstrap.Tab.getOrCreateInstance(tab).show();
});
function initialize() {
bindFields();
}
// Simulador de retiro: al cambiar de persona o de fecha, las bases propuestas se calculan de nuevo.
document.addEventListener('change', event => {
    const form = event.target.closest?.('[data-nm-retiro]');
    if (!form || !['contratoId', 'retiro'].includes(event.target.name)) return;
    for (const name of ['variable', 'diasVacaciones', 'desdePrima', 'desdeCesantias']) if (form.elements[name]) form.elements[name].value = '';
});
document.addEventListener('click', event => {
    if (event.target.closest('[data-nm-print]')) window.print();
    const density = event.target.closest('[data-nm-density]');
    if (density) {
        const card = density.closest('.nm-data-card');
        const compact = card.classList.toggle('nm-is-compact');
        density.setAttribute('aria-pressed', String(compact));
        density.textContent = compact ? 'Vista amplia' : 'Vista compacta';
    }
});
function bindFields() {
document.querySelectorAll('[data-nm-filter]').forEach(input => {
    if (prepared.has(input)) return;
    const table = document.querySelector(input.dataset.nmFilter);
    if (!table) return;
    prepared.add(input);
    const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('es');
    input.addEventListener('input', () => {
        if (table.dataset.listadoPreparado) { table.dispatchEvent(new CustomEvent('listado:filtrar', { detail: input.value })); return; }
        const text = normalize(input.value.trim());
        let visible = 0;
        table.querySelectorAll('tbody tr').forEach(row => {
            row.hidden = !normalize(row.textContent).includes(text);
            if (!row.hidden) visible++;
        });
        const empty = table.closest('.nm-data-card')?.querySelector('.nm-table-empty');
        if (empty) empty.hidden = visible > 0 || table.tBodies[0].rows.length === 0;
    });
});
document.querySelectorAll('[data-nm-bases]').forEach(form => {
    if (prepared.has(form)) return; prepared.add(form);
    const changed = new Set();
    form.addEventListener('input', event => {
        if (!event.target.name?.startsWith('Filas[')) return;
        changed.add(event.target.closest('tr'));
        const status = form.querySelector('[data-nm-edited]');
        if (status) status.textContent = `${changed.size} colaboradores con ajustes pendientes de guardar.`;
    });
});
document.querySelectorAll('[data-nm-form]').forEach(form => {
    if (prepared.has(form)) return; prepared.add(form);
    const required = [...form.querySelectorAll('[required]:not([type="hidden"])')];
    const progress = form.querySelector('[data-nm-progress]');
    const label = form.querySelector('[data-nm-progress-label]');
    const refresh = () => {
        const completed = required.filter(input => input.value.trim() && input.checkValidity()).length;
        if (progress) { progress.max = Math.max(1, required.length); progress.value = completed; }
        if (label) label.textContent = `${completed} de ${required.length} campos obligatorios completos`;
    };
    form.addEventListener('input', refresh); form.addEventListener('change', refresh); refresh();
});

}
initialize();
document.addEventListener('sigav:content-updated', initialize);
})();
// Nombre de los botones que solo muestran un icono. Va sobre la página para que la tabla no lo recorte.
(() => {
    'use strict';
    let consejo;
    const quitar = () => { consejo?.remove(); consejo = undefined; };
    const mostrar = evento => {
        const boton = evento.target.closest?.('[data-consejo]'); if (!boton) return;
        quitar(); consejo = document.createElement('div'); consejo.className = 'nm-consejo'; consejo.setAttribute('aria-hidden', 'true'); consejo.textContent = boton.dataset.consejo;
        document.body.append(consejo); const r = boton.getBoundingClientRect(), ancho = consejo.offsetWidth;
        consejo.style.left = Math.max(8, Math.min(innerWidth - ancho - 8, r.left + r.width / 2 - ancho / 2)) + 'px';
        consejo.style.top = (r.top > 44 ? r.top - consejo.offsetHeight - 6 : r.bottom + 6) + 'px';
    };
    document.addEventListener('pointerover', evento => { if (evento.pointerType === 'mouse') mostrar(evento); });
    document.addEventListener('focusin', evento => { if (evento.target.matches?.(':focus-visible')) mostrar(evento); });
    document.addEventListener('pointerout', evento => { if (evento.target.closest?.('[data-consejo]')) quitar(); });
    document.addEventListener('focusout', quitar); document.addEventListener('click', quitar); document.addEventListener('scroll', quitar, true);
})();
