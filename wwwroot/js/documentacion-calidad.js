(() => {
    function abrir() {
        let id;
        try { id = decodeURIComponent(location.hash.slice(1)); } catch { return; }
        const tema = document.getElementById(id);
        if (!tema?.matches('.cal-manual-topic')) return;
        document.querySelectorAll('.cal-manual-topic[open]').forEach(t => { if (t !== tema) t.open = false; });
        tema.open = true;
        requestAnimationFrame(() => tema.scrollIntoView({ block: 'start' }));
    }
    window.addEventListener('hashchange', abrir);
    document.addEventListener('click', event => {
        const a = event.target.closest('.cal-manual-index a');
        if (!a) return;
        if (a.hash === location.hash) abrir();
    });
    abrir();
})();
