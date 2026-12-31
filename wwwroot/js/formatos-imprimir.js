document.querySelector('[data-imprimir]')?.addEventListener('click', () => print());
if (new URLSearchParams(location.search).get('auto') === '1') addEventListener('load', () => print());
