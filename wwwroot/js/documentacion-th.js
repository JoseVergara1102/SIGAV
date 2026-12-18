(() => {
    function openTopic(hash) {
        if (!hash || hash === '#') return;
        let id;
        try { id = decodeURIComponent(hash.slice(1)); } catch { return; }
        const topic = document.getElementById(id);
        if (!topic?.matches('.th-manual-topic')) return;
        document.querySelectorAll('.th-manual-topic[open]').forEach(item => { if (item !== topic) item.open = false; });
        topic.open = true;
        requestAnimationFrame(() => topic.scrollIntoView({ block: 'start' }));
    }
    document.querySelectorAll('.th-manual-index a[href^="#"]').forEach(link => {
        link.addEventListener('click', () => openTopic(link.hash));
    });
    window.addEventListener('hashchange', () => openTopic(location.hash));
    openTopic(location.hash);
})();
