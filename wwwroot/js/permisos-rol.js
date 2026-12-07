(() => {
    const form = document.getElementById('accesosRol');
    if (!form) return;
    const rows = [...form.querySelectorAll('[data-modulo]')];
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
    });
})();
