document.querySelector('[data-print]')?.addEventListener('click', event => {
    const url = new URL(location.href);
    url.searchParams.set('pdf', '1');
    event.currentTarget.textContent = 'Generando PDF…';
    event.currentTarget.disabled = true;
    location.assign(url);
});