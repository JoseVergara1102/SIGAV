(() => {
    const modal = document.getElementById('buscarColaboradorModal');
    if (!modal || !window.bootstrap) return;
    const dialog = bootstrap.Modal.getOrCreateInstance(modal);
    const search = document.getElementById('buscarColaboradorTexto');
    const results = document.getElementById('buscarColaboradorResultados');
    const status = document.getElementById('buscarColaboradorEstado');
    const previous = document.getElementById('buscarColaboradorAnterior');
    const next = document.getElementById('buscarColaboradorSiguiente');
    const pageLabel = document.getElementById('buscarColaboradorPagina');
    let picker, opener, page = 1, request, timer, revision = 0;
    const chosen = root => [...root.querySelectorAll('[data-colaborador-valores] input')].map(input => input.value).filter(Boolean);
    function update(root) {
        const count = chosen(root).length;
        root.querySelector('[data-colaborador-resumen]').textContent = count ? (root.dataset.multiple === 'true' ? count + ' colaboradores elegidos' : 'Colaborador elegido') : root.dataset.vacio;
        root.querySelector('[data-colaborador-error]').textContent = '';
    }
    function add(item) {
        const root = picker;
        const many = root.dataset.multiple === 'true';
        if (chosen(root).includes(String(item.id))) return;
        if (many && chosen(root).length >= 200) { status.textContent = 'Puedes elegir hasta 200 colaboradores por asignación.'; return; }
        const values = root.querySelector('[data-colaborador-valores]');
        const chips = root.querySelector('[data-colaborador-elegidos]');
        if (!many) { values.replaceChildren(); chips.replaceChildren(); }
        const hidden = document.createElement('input'); hidden.type = 'hidden'; hidden.name = root.dataset.campo; hidden.value = item.id;
        if (!many) hidden.id = root.dataset.campo;
        values.append(hidden);
        const chip = document.createElement('div'); chip.className = 'colaborador-elegido'; chip.dataset.id = item.id;
        const title = document.createElement('span'); title.textContent = item.nombre + ' ';
        const detail = document.createElement('small'); detail.textContent = item.identificacion; title.append(detail);
        const remove = document.createElement('button'); remove.type = 'button'; remove.className = 'icon-button'; remove.dataset.colaboradorQuitar = ''; remove.setAttribute('aria-label', 'Quitar ' + item.nombre); remove.textContent = '×';
        chip.append(title, remove); chips.append(chip); update(root);
        hidden.dispatchEvent(new Event('change', {bubbles: true}));
        if (!many) dialog.hide();
        else renderSelection();
    }
    function renderSelection() {
        const ids = chosen(picker);
        for (const button of results.querySelectorAll('[data-elegir-id]')) {
            const selected = ids.includes(button.dataset.elegirId);
            button.disabled = selected; button.textContent = selected ? 'Agregado' : 'Elegir';
        }
    }
    async function load(targetPage = 1) {
        clearTimeout(timer); request?.abort(); const current = ++revision;
        results.replaceChildren(); previous.disabled = true; next.disabled = true;
        page = targetPage; pageLabel.textContent = 'Página ' + page;
        const root = picker;
        request = new AbortController(); status.textContent = 'Buscando colaboradores…';
        const url = new URL(modal.dataset.busquedaUrl, location.origin);
        url.search = new URLSearchParams({modulo: root.dataset.modulo, q: search.value.trim(), pagina: page, soloActivos: root.dataset.activos, conCuenta: root.dataset.cuenta, valorUsuario: root.dataset.usuario});
        try {
            const response = await fetch(url, {signal: request.signal, cache: 'no-store'});
            if (!response.ok) throw new Error();
            const data = await response.json(); if (current !== revision || root !== picker) return;
            status.textContent = data.total ? data.total + ' coincidencias · Elige el colaborador que corresponda.' : 'No se encontraron colaboradores con esa búsqueda.';
            for (const item of data.items) {
                const row = document.createElement('article'); row.className = 'colaborador-resultado';
                const content = document.createElement('div');
                const name = document.createElement('strong'); name.textContent = item.nombre;
                const identification = document.createElement('span'); identification.textContent = item.identificacion + (item.activo ? '' : ' · Inactivo');
                const job = document.createElement('small'); job.textContent = [item.cargo, item.dependencia].filter(Boolean).join(' · ');
                content.append(name, identification, job);
                const button = document.createElement('button'); button.type = 'button'; button.className = 'btn btn-sm btn-outline-primary'; button.dataset.elegirId = item.id; button.textContent = 'Elegir'; button.addEventListener('click', () => add(item));
                row.append(content, button); results.append(row);
            }
            previous.disabled = page <= 1; next.disabled = !data.hayMas; renderSelection();
        } catch (error) {
            if (current === revision && error.name !== 'AbortError') status.textContent = 'No se pudo consultar. Intenta nuevamente o verifica tus permisos.';
        }
    }
    document.addEventListener('click', event => {
        const open = event.target.closest('[data-colaborador-abrir]');
        if (open) {
            request?.abort(); clearTimeout(timer); revision++; picker = open.closest('[data-colaborador-picker]'); opener = open;
            search.value = ''; results.replaceChildren(); status.textContent = 'Cargando colaboradores…';
            page = 1; pageLabel.textContent = 'Página 1'; previous.disabled = true; next.disabled = true;
            dialog.show(open); load(1); return;
        }
        const remove = event.target.closest('[data-colaborador-quitar]');
        if (remove) {
            const root = remove.closest('[data-colaborador-picker]'); const chip = remove.closest('[data-id]');
            for (const input of root.querySelectorAll('[data-colaborador-valores] input')) if (input.value === chip.dataset.id) input.remove();
            chip.remove();
            if (root.dataset.multiple !== 'true' && !chosen(root).length) {
                const empty = document.createElement('input'); empty.type = 'hidden'; empty.name = root.dataset.campo; empty.id = root.dataset.campo; root.querySelector('[data-colaborador-valores]').append(empty);
            }
            update(root);
            root.querySelector('[data-colaborador-valores] input')?.dispatchEvent(new Event('change', {bubbles: true}));
        }
    });
    document.addEventListener('submit', event => {
        for (const root of event.target.querySelectorAll('[data-colaborador-picker][data-obligatorio="true"]')) {
            if (!chosen(root).length) {
                event.preventDefault(); event.stopImmediatePropagation(); root.querySelector('[data-colaborador-error]').textContent = 'Busca y elige al menos un colaborador.'; root.querySelector('[data-colaborador-abrir]').focus(); return;
            }
        }
    }, true);
    modal.addEventListener('shown.bs.modal', () => search.focus());
    modal.addEventListener('hidden.bs.modal', () => { request?.abort(); clearTimeout(timer); revision++; opener?.focus(); });
    document.getElementById('buscarColaboradorFormulario').addEventListener('submit', event => { event.preventDefault(); load(1); });
    search.addEventListener('input', () => {
        clearTimeout(timer); request?.abort(); revision++; results.replaceChildren(); previous.disabled = true; next.disabled = true;
        status.textContent = 'Buscando colaboradores…';
        timer = setTimeout(() => load(1), 300);
    });
    previous.addEventListener('click', () => load(page - 1)); next.addEventListener('click', () => load(page + 1));
})();
