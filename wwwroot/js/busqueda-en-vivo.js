// Las consultas GET reutilizan sus filtros y permisos del servidor. Nunca envía formularios POST.
(() => {
    'use strict';
    const main = document.getElementById('mainContent');
    if (!main || !document.body.classList.contains('admin-app')) return;
    const textTypes = new Set(['text', 'search', 'email', 'tel', 'number']);
    const queryTypes = new Set([...textTypes, 'date', 'month']);
    const pageNames = ['pagina', 'page', 'pagenumber', 'pageindex'];
    const download = url => /\/(?:Exportar[^/]*|Descargar[^/]*|Plantilla|Imprimir[^/]*)(?:\/|$)/i.test(url.pathname);
    let timer, request, revision = 0, busyForm;

    function eligible(form, submitter) {
        if (!(form instanceof HTMLFormElement) || !main.contains(form) || form.method.toLowerCase() !== 'get' || form.dataset.liveSearch === 'off') return false;
        const target = submitter?.getAttribute('formtarget') || form.target;
        if (target && target.toLowerCase() !== '_self') return false;
        const url = new URL(submitter?.getAttribute('formaction') || form.action, location.href);
        return url.origin === location.origin && !download(url) && !form.hasAttribute('data-download') && !submitter?.hasAttribute('data-download') &&
            ([...form.elements].some(input => input.name && !input.disabled && (input instanceof HTMLSelectElement || input instanceof HTMLInputElement && queryTypes.has(input.type) && !input.readOnly && !input.hasAttribute('data-table-filter') && !input.hasAttribute('data-nm-filter'))) || !!form.querySelector('[data-colaborador-picker],[data-af-picker]'));
    }
    function signature(form) {
        return new URL(form.getAttribute('action') || location.pathname, location.href).pathname + '|' +
            [...form.elements].filter(input => input.name).map(input => input.name).sort().join('|');
    }
    function status(form, message, error = false) {
        let label = form.querySelector('[data-live-search-status]');
        if (!label) {
            label = document.createElement('span'); label.dataset.liveSearchStatus = 'true';
            label.setAttribute('role', 'status'); label.setAttribute('aria-live', 'polite'); label.setAttribute('aria-atomic', 'true'); form.append(label);
        }
        label.className = error ? 'live-search-error small text-danger' : 'visually-hidden'; label.textContent = message;
    }
    function cancel() {
        clearTimeout(timer); request?.abort(); request = undefined; revision++;
        if (busyForm) { busyForm.removeAttribute('aria-busy'); busyForm.classList.remove('is-live-searching'); }
        busyForm = undefined; main.removeAttribute('aria-busy');
    }
    function unsavedEdits() {
        return [...main.querySelectorAll('form')].filter(form => form.method.toLowerCase() === 'post').some(form =>
            [...form.elements].some(input => {
                if (!input.name || input.disabled || input.readOnly || ['hidden', 'submit', 'button', 'reset'].includes(input.type)) return false;
                if (input instanceof HTMLSelectElement) return [...input.options].some(option => option.selected !== option.defaultSelected) && input.value !== (input.querySelector('[selected]')?.value ?? input.options[0]?.value ?? '');
                if (input.type === 'checkbox' || input.type === 'radio') return input.checked !== input.defaultChecked;
                if (input.type === 'file') return input.files.length > 0;
                return 'defaultValue' in input && input.value !== input.defaultValue;
            }));
    }
    function destination(form, submitter) {
        const url = new URL(submitter?.getAttribute('formaction') || form.action, location.href);
        const data = new FormData(form); const query = new URLSearchParams();
        for (const [name, value] of data) if (typeof value === 'string') query.append(name, value);
        if (submitter?.name) query.append(submitter.name, submitter.value);
        for (const name of [...query.keys()]) if (pageNames.includes(name.toLowerCase())) query.set(name, '1');
        url.search = query.toString(); url.hash = ''; return url;
    }
    async function search(form, submitter) {
        cancel();
        if (!form.isConnected || !eligible(form, submitter) || !form.noValidate && form.matches(':invalid')) return;
        if (unsavedEdits()) { status(form, 'Guarda los cambios pendientes antes de cambiar la búsqueda.', true); return; }
        const current = revision, controller = new AbortController(), url = destination(form, submitter), key = signature(form);
        request = controller; busyForm = form; form.setAttribute('aria-busy', 'true'); main.setAttribute('aria-busy', 'true'); form.classList.add('is-live-searching'); status(form, 'Buscando…');
        try {
            const response = await fetch(url, { signal: controller.signal, credentials: 'same-origin', cache: 'no-store', headers: { Accept: 'text/html', 'X-Requested-With': 'XMLHttpRequest' } });
            if (current !== revision) return;
            const finalUrl = new URL(response.url || url, location.href);
            if (response.redirected && /\/Cuenta\/(?:Login|AccesoDenegado)/i.test(finalUrl.pathname)) { location.assign(finalUrl.href); return; }
            if (!response.ok || !response.headers.get('content-type')?.includes('text/html')) throw new Error('No se recibieron resultados.');
            const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
            if (current !== revision) return;
            const content = doc.getElementById('mainContent');
            const filters = content && [...content.querySelectorAll('form')].find(candidate => candidate.method.toLowerCase() === 'get' && signature(candidate) === key);
            if (!content || !doc.body.classList.contains('admin-app')) throw new Error('No se encontraron los resultados de la consulta.');
            // La respuesta es válida pero trae otros campos: se abre completa en lugar de descartarla.
            if (!filters) { if (!unsavedEdits()) location.assign(finalUrl.href); else status(form, 'Guarda los cambios pendientes antes de cambiar la búsqueda.', true); return; }
            if (unsavedEdits()) { status(form, 'Guarda los cambios pendientes antes de cambiar la búsqueda.', true); return; }
            const focused = form.contains(document.activeElement) ? document.activeElement : null;
            const selection = focused instanceof HTMLInputElement && focused.selectionStart !== null ? [focused.selectionStart, focused.selectionEnd, focused.selectionDirection] : null;
            const top = scrollY, left = scrollX;
            // Los enlaces de impresión y descarga deben corresponder al filtro recién consultado.
            const links = [...filters.querySelectorAll('a[href]')];
            for (const [index, link] of [...form.querySelectorAll('a[href]')].entries()) {
                const updated = links.find(candidate => candidate.id && candidate.id === link.id) || links.find(candidate => candidate.textContent.trim() === link.textContent.trim()) || links[index];
                if (updated) link.setAttribute('href', updated.getAttribute('href'));
            }
            // Mantiene el formulario original: sus valores, selectores, eventos y cursor siguen disponibles.
            filters.replaceWith(form); content.querySelectorAll('script:not([type="application/json"])').forEach(script => script.remove());
            main.replaceChildren(...content.childNodes);
            document.title = doc.title || document.title;
            history.replaceState(history.state, '', finalUrl.href);
            document.dispatchEvent(new CustomEvent('sigav:content-updated', { detail: { root: main, search: true } }));
            if (focused?.isConnected) {
                focused.focus({ preventScroll: true });
                if (selection) focused.setSelectionRange(...selection);
            }
            window.scrollTo({ top, left, behavior: 'instant' });
            status(form, 'Resultados actualizados.');
        } catch (error) {
            if (error.name !== 'AbortError' && current === revision) status(form, 'No se pudo actualizar la búsqueda. Intenta nuevamente con el botón Buscar.', true);
        } finally {
            if (current === revision) { request = undefined; form.removeAttribute('aria-busy'); form.classList.remove('is-live-searching'); main.removeAttribute('aria-busy'); busyForm = undefined; }
        }
    }
    function schedule(input) {
        const form = input.form;
        if (!eligible(form) || !input.name || input.hasAttribute('data-table-filter') || input.hasAttribute('data-nm-filter')) return;
        cancel(); timer = setTimeout(() => search(form), 350);
    }
    document.addEventListener('input', event => {
        if (event.isComposing || !(event.target instanceof HTMLInputElement) || !textTypes.has(event.target.type)) return;
        schedule(event.target);
    });
    document.addEventListener('compositionstart', event => { if (eligible(event.target.form)) cancel(); });
    document.addEventListener('compositionend', event => { if (event.target instanceof HTMLInputElement) schedule(event.target); });
    document.addEventListener('change', event => {
        if (event.target instanceof HTMLSelectElement || event.target instanceof HTMLInputElement && (['date', 'month', 'checkbox', 'radio'].includes(event.target.type) || event.target.matches('[data-colaborador-valores] input,[data-af-value]'))) schedule(event.target);
    });
    document.addEventListener('submit', event => {
        if (main.contains(event.target) && event.target.method?.toLowerCase() === 'post') { cancel(); return; }
        if (!eligible(event.target, event.submitter)) return;
        event.preventDefault(); search(event.target, event.submitter);
    }, true);
    document.addEventListener('click', event => { const link = event.target.closest('a[href]'); if (link && link.origin === location.origin && !link.hash && !link.target) cancel(); }, true);
    window.addEventListener('pagehide', cancel);
})();
