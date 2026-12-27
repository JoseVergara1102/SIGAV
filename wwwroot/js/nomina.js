(() => {
const prepared = new WeakSet();
function initialize() {
const workflow = document.querySelector('.nm-workflow');
const activeStep = workflow?.querySelector('[aria-current="page"]');
if (activeStep && workflow.scrollWidth > workflow.clientWidth) {
    workflow.scrollLeft += activeStep.getBoundingClientRect().left - workflow.getBoundingClientRect().left - (workflow.clientWidth - activeStep.offsetWidth) / 2;
}
bindFields();
}
document.addEventListener('click', event => {
    if (event.target.closest('[data-nm-print]')) window.print();
    const opener = event.target.closest('[data-nm-open]');
    if (opener) {
        const details = document.getElementById(opener.hash.slice(1));
        if (details) details.open = true;
    }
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
