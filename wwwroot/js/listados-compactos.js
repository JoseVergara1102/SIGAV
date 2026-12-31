(() => {
    'use strict';
    const normalizar = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('es');
    function secciones(root, index) {
        if (root.dataset.seccionesPreparadas) return;
        const panels = Array.from(root.children).filter(child => child.matches('section,details') && child.querySelector('h2,summary'));
        if (panels.length < 2) return;
        root.dataset.seccionesPreparadas = 'true';
        const nav = document.createElement('div'); nav.className = 'catalogo-grupos'; nav.setAttribute('role', 'tablist'); nav.setAttribute('aria-label', 'Secciones de administración');
        let selected = 0;
        const key = `sigav-secciones:${location.pathname}:${index}`;
        try { selected = Math.min(panels.length - 1, Math.max(0, Number(sessionStorage.getItem(key)) || 0)); } catch {}
        const buttons = panels.map((panel, i) => {
            const button = document.createElement('button'); button.type = 'button'; button.className = 'catalogo-tab'; button.textContent = panel.querySelector('h2,summary').textContent.trim();
            button.id = `seccion-${index}-tab-${i}`; button.setAttribute('role', 'tab'); button.setAttribute('aria-controls', `seccion-${index}-panel-${i}`);
            panel.id = `seccion-${index}-panel-${i}`; panel.setAttribute('role', 'tabpanel'); panel.setAttribute('aria-labelledby', button.id); panel.tabIndex = 0;
            button.addEventListener('click', () => activar(i));
            button.addEventListener('keydown', event => {
                let target;
                if (event.key === 'ArrowRight') target = (i + 1) % panels.length;
                if (event.key === 'ArrowLeft') target = (i + panels.length - 1) % panels.length;
                if (event.key === 'Home') target = 0;
                if (event.key === 'End') target = panels.length - 1;
                if (target !== undefined) { event.preventDefault(); activar(target); buttons[target].focus(); }
            });
            nav.append(button); return button;
        });
        function activar(i) {
            panels.forEach((panel, j) => { panel.hidden = j !== i; if (j === i && panel.tagName === 'DETAILS') panel.open = true; });
            buttons.forEach((button, j) => { button.setAttribute('aria-selected', String(j === i)); button.tabIndex = j === i ? 0 : -1; });
            try { sessionStorage.setItem(key, String(i)); } catch {}
        }
        root.before(nav); activar(selected);
    }
    function tarjetas(root, index) {
        if (root.dataset.tarjetasPreparadas) return;
        const items = Array.from(root.children).filter(child => child.matches('article,.ops-admin-row') && (child.tagName !== 'DETAILS' || child.querySelector('input[name="Id"]')));
        if (items.length <= 15 || root.closest('fieldset[disabled]')) return;
        root.dataset.tarjetasPreparadas = 'true';
        root.classList.add('coleccion-compacta');
        const bar = document.createElement('div'); bar.className = 'listado-herramientas';
        const label = document.createElement('label'); label.textContent = 'Filtrar estos registros'; label.htmlFor = `tarjetas-${index}-buscar`;
        const search = document.createElement('input'); search.id = label.htmlFor; search.type = 'search'; search.className = 'form-control form-control-sm'; search.placeholder = 'Nombre, estado o referencia…';
        const box = document.createElement('div'); box.className = 'listado-busqueda'; box.append(label, search); bar.append(box);
        const footer = document.createElement('div'); footer.className = 'listado-paginacion';
        const status = document.createElement('span'); status.setAttribute('role', 'status');
        const nav = document.createElement('nav'); nav.setAttribute('aria-label', 'Páginas de registros');
        const before = document.createElement('button'); before.type = 'button'; before.className = 'btn btn-sm btn-outline-secondary'; before.textContent = 'Anterior';
        const after = document.createElement('button'); after.type = 'button'; after.className = before.className; after.textContent = 'Siguiente'; nav.append(before, after); footer.append(status, nav);
        items[0].before(bar); items[items.length - 1].after(footer);
        const haystack = items.map(item => normalizar(item.querySelector('summary')?.textContent || item.textContent));
        let page = 1;
        function pintar() {
            const query = normalizar(search.value.trim()); const filtered = items.filter((item, i) => haystack[i].includes(query));
            const pages = Math.max(1, Math.ceil(filtered.length / 15)); page = Math.min(page, pages);
            items.forEach(item => { item.hidden = true; }); filtered.slice((page - 1) * 15, page * 15).forEach(item => { item.hidden = false; });
            before.disabled = page === 1; after.disabled = page === pages;
            status.textContent = filtered.length ? `${(page - 1) * 15 + 1}–${Math.min(page * 15, filtered.length)} de ${filtered.length} registros · Página ${page} de ${pages}` : 'No hay coincidencias en estos registros.';
        }
        search.addEventListener('input', () => { page = 1; pintar(); }); before.addEventListener('click', () => { page--; pintar(); }); after.addEventListener('click', () => { page++; pintar(); }); pintar();
    }
    function preparar(table, index) {
        if (table.closest('.iv-workspace')?.querySelector('.iv-pagination')) return;
        const body = table.tBodies[0];
        if (!body || table.dataset.listadoPreparado || table.closest('[data-listado="manual"],fieldset[disabled]') || table.querySelector('tbody input[type="checkbox"],tbody table')) return;
        const rows = Array.from(body.rows);
        if (rows.length <= 15 || rows.some(row => Array.from(row.cells).some(cell => cell.rowSpan > 1))) return;
        table.dataset.listadoPreparado = 'true';
        const host = table.closest('.table-responsive') || table;
        host.classList.add('listado-compacto');
        const heading = host.closest('section,article,.card,.af-card,.th-card')?.querySelector('h2,h3');
        const name = heading?.textContent.trim() || table.caption?.textContent.trim() || 'Registros';
        const uid = `listado-${index}`;
        const bar = document.createElement('div');
        bar.className = 'listado-herramientas';
        const label = document.createElement('label');
        label.htmlFor = `${uid}-buscar`; label.textContent = 'Filtrar estos resultados';
        const input = document.createElement('input');
        input.id = label.htmlFor; input.type = 'search'; input.className = 'form-control form-control-sm'; input.placeholder = 'Escribe para filtrar…'; input.autocomplete = 'off';
        const search = document.createElement('div'); search.className = 'listado-busqueda'; search.append(label, input);
        const sizeLabel = document.createElement('label'); sizeLabel.textContent = 'Filas'; sizeLabel.htmlFor = `${uid}-tamano`;
        const size = document.createElement('select'); size.id = sizeLabel.htmlFor; size.className = 'form-select form-select-sm';
        [15].forEach(value => size.add(new Option(String(value), String(value))));
        const sizing = document.createElement('div'); sizing.className = 'listado-tamano'; sizing.append(sizeLabel, size);
        bar.append(search, sizing);
        const footer = document.createElement('div'); footer.className = 'listado-paginacion';
        const status = document.createElement('span'); status.setAttribute('role', 'status'); status.setAttribute('aria-live', 'polite');
        const nav = document.createElement('nav'); nav.setAttribute('aria-label', `Páginas de ${name}`);
        const previous = document.createElement('button'); previous.type = 'button'; previous.textContent = 'Anterior'; previous.className = 'btn btn-sm btn-outline-secondary';
        const pageLabel = document.createElement('span');
        const next = document.createElement('button'); next.type = 'button'; next.textContent = 'Siguiente'; next.className = 'btn btn-sm btn-outline-secondary';
        nav.append(previous, pageLabel, next); footer.append(status, nav);
        const propio = table.id && document.querySelector(`[data-nm-filter="#${table.id}"]`);
        if (propio) table.addEventListener('listado:filtrar', evento => { input.value = evento.detail; page = 1; pintar(); }); else host.before(bar);
        host.after(footer);
        const haystack = rows.map(row => normalizar(Array.from(row.cells).filter(cell => !cell.querySelector('form,button:not([data-ficha])')).map(cell => cell.textContent).join(' ')));
        let page = 1;
        const empty = document.createElement('tr'); empty.className = 'listado-sin-coincidencias';
        const emptyCell = document.createElement('td'); emptyCell.colSpan = Math.max(1, rows[0].cells.length); emptyCell.textContent = 'No hay coincidencias en estos resultados.'; empty.append(emptyCell); empty.hidden = true; body.append(empty);
        function pintar() {
            const query = normalizar(input.value.trim());
            const filtered = rows.filter((row, i) => !query || haystack[i].includes(query));
            const count = Number(size.value); const pages = Math.max(1, Math.ceil(filtered.length / count)); page = Math.min(page, pages);
            rows.forEach(row => { row.hidden = true; });
            filtered.slice((page - 1) * count, page * count).forEach(row => { row.hidden = false; });
            empty.hidden = filtered.length > 0;
            previous.disabled = page <= 1; next.disabled = page >= pages;
            pageLabel.textContent = `${page} / ${pages}`;
            status.textContent = filtered.length ? `${(page - 1) * count + 1}–${Math.min(page * count, filtered.length)} de ${filtered.length} resultados${query ? ` · ${rows.length} en el conjunto consultado` : ''}` : 'Sin coincidencias';
        }
        input.addEventListener('input', () => { page = 1; pintar(); });
        size.addEventListener('change', () => { page = 1; pintar(); });
        previous.addEventListener('click', () => { page--; pintar(); });
        next.addEventListener('click', () => { page++; pintar(); });
        // Oculta filas únicamente después de instalar todos los controles; sin JS se conserva la tabla completa.
        pintar();
    }
    function iniciar() {
        if (!document.body.classList.contains('admin-app')) return;
        // Mantiene la edición deshabilitada, permitiendo usar los controles de lectura que se agregan después.
        for(const fieldset of document.querySelectorAll('#mainContent fieldset[disabled]')){
            if(!fieldset.querySelector('table,.ops-admin-row'))continue;
            fieldset.querySelectorAll('input,select,textarea,button').forEach(control=>{control.disabled=true;});
            fieldset.disabled=false;fieldset.dataset.soloLectura='true';
        }
        document.querySelectorAll('#mainContent table').forEach(preparar);
        document.querySelectorAll('#mainContent [data-secciones]').forEach(secciones);
        document.querySelectorAll('#mainContent .ops-admin-sections>section,#mainContent [data-lista-tarjetas],#mainContent .module-grid').forEach(tarjetas);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', iniciar); else iniciar();
    document.addEventListener('sigav:content-updated', iniciar);
})();
