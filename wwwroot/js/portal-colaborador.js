document.querySelectorAll('[data-portal-tab]').forEach(link => {
    link.addEventListener('click', event => {
        const target = link.dataset.portalTab;
        const tab = document.querySelector('.th-portal-tabs [data-bs-target="' + target + '"]');
        if (!tab || !window.bootstrap?.Tab) return;
        event.preventDefault();
        bootstrap.Tab.getOrCreateInstance(tab).show();
        document.querySelector(target)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
});
