(() => {
  'use strict';
  const modules = document.querySelector('.cal-modules');
  if (!modules) return;
  const key = 'sigav.calidad.view.' + (document.querySelector('meta[name="sigav-user"]')?.content || 'anon');
  function view(value) {
    modules.classList.toggle('is-list', value === 'list');
    document.querySelectorAll('[data-cal-view]').forEach(b => b.setAttribute('aria-pressed', String(b.dataset.calView === value)));
  }
  try { view(localStorage.getItem(key) === 'list' ? 'list' : 'cards'); } catch { view('cards'); }
  document.querySelectorAll('[data-cal-view]').forEach(button => button.addEventListener('click', () => { view(button.dataset.calView); try { localStorage.setItem(key, button.dataset.calView); } catch { /* Preferencia temporal. */ } }));
  const normalize = text => text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  document.getElementById('calModuleSearch').addEventListener('input', event => {
    const term = normalize(event.target.value.trim());
    const cards = [...modules.querySelectorAll('.cal-module')];
    cards.forEach(card => { card.hidden = !normalize(card.querySelector('h3').textContent + ' ' + card.querySelector('p').textContent).includes(term); });
    document.getElementById('calModuleEmpty').hidden = cards.some(card => !card.hidden);
  });
})();
