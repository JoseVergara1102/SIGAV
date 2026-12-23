(() => {
    const form = document.getElementById('accesosRol');
    if (!form) return;
    const rows = [...form.querySelectorAll('[data-modulo]')];
    const groups = [...form.querySelectorAll('.permission-group')];
    const initial = new Map(rows.map(row => [row, row.querySelector('.acceso-modulo').checked]));
    const search = document.getElementById('permissionsSearch');
    const expand = document.getElementById('permissionsExpand');
    const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
    function refresh() {
        document.getElementById('permissionsEnabled').textContent = rows.filter(row => row.querySelector('.acceso-modulo').checked).length;
        for (const group of groups) {
            group.querySelector('[data-group-count]').textContent = `${[...group.querySelectorAll('.acceso-modulo')].filter(input => input.checked).length} habilitados`;
        }
        const changed = rows.filter(row => initial.get(row) !== row.querySelector('.acceso-modulo').checked).length;
        const status = document.getElementById('permissionsChanges');
        if (status) status.textContent = changed ? `${changed} accesos con cambios sin guardar.` : 'Los cambios se aplican al guardar. Deshabilitar retira también las acciones.';
    }
    document.getElementById('permissionsFilters').hidden = false;
    let beforeSearch;
    search.addEventListener('input', () => {
        const term = normalize(search.value.trim());
        if (term && !beforeSearch) beforeSearch = new Map(groups.map(group => [group, group.open]));
        for (const group of groups) {
            const groupMatch = normalize(group.querySelector('strong').textContent).includes(term);
            for (const row of group.querySelectorAll('[data-modulo]')) row.hidden = !!term && !groupMatch && !normalize(row.dataset.search).includes(term);
            group.hidden = ![...group.querySelectorAll('[data-modulo]')].some(row => !row.hidden);
            if (term) group.open = !group.hidden;
            else if (beforeSearch) group.open = beforeSearch.get(group);
        }
        if (!term) beforeSearch = undefined;
        document.getElementById('permissionsEmpty').hidden = !term || groups.some(group => !group.hidden);
    });
    function syncExpand() {
        const allOpen = groups.filter(group => !group.hidden).every(group => group.open);
        expand.textContent = allOpen ? 'Contraer todos' : 'Expandir todos';
        expand.setAttribute('aria-expanded', String(allOpen));
    }
    expand.addEventListener('click', () => {
        const visible = groups.filter(group => !group.hidden);
        const open = !visible.every(group => group.open);
        visible.forEach(group => { group.open = open; });
        syncExpand();
    });
    groups.forEach(group => group.addEventListener('toggle', syncExpand));
    refresh();
    syncExpand();
    form.addEventListener('change', event => {
        if (!event.target.matches('.acceso-modulo')) return;
        const row = event.target.closest('[data-modulo]');
        const checked = event.target.checked;
        const visited = new Set();
        function hijos(parent) {
            if (visited.has(parent)) return;
            visited.add(parent);
            for (const child of rows.filter(r => r.dataset.padre === parent)) {
                child.querySelector('.acceso-modulo').checked = checked;
                hijos(child.dataset.modulo);
            }
        }
        hijos(row.dataset.modulo);
        if (checked) {
            let parent = row.dataset.padre;
            while (parent && !visited.has(parent)) {
                visited.add(parent);
                const ancestor = rows.find(r => r.dataset.modulo === parent);
                if (!ancestor) break;
                ancestor.querySelector('.acceso-modulo').checked = true;
                parent = ancestor.dataset.padre;
            }
        }
        refresh();
    });
})();
