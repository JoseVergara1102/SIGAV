(() => {
  'use strict';
  const root = document.documentElement;
  const options = [...document.querySelectorAll('[data-paleta-opcion]')];
  const update = () => options.forEach(o => o.setAttribute('aria-pressed', String(o.dataset.paletaOpcion === root.dataset.paleta)));
  options.forEach(option => option.addEventListener('click', () => {
    root.dataset.paleta = option.dataset.paletaOpcion;
    try { localStorage.setItem('sigav.color', root.dataset.paleta); } catch { /* La paleta se aplica aunque no se pueda guardar. */ }
    update();
  }));
  update();
})();
