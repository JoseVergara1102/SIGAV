(() => {
  'use strict';
  const main = document.getElementById('mainContent');
  if (!main || !document.body.classList.contains('admin-app')) return;
  const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  for (const panel of main.querySelectorAll('[data-priority-panel]')) {
    const cards = [...panel.querySelectorAll('[data-priority-card]')];
    const buttons = [...panel.querySelectorAll('[data-priority-filter]')];
    panel.querySelector('[data-priority-controls]').hidden = false;
    for (const button of buttons) button.addEventListener('click', () => {
      const pending = button.dataset.priorityFilter === 'pending';
      let count = 0;
      for (const card of cards) { card.hidden = pending && card.dataset.pending !== 'true'; if (!card.hidden) count++; }
      for (const item of buttons) item.setAttribute('aria-pressed', String(item === button));
      panel.querySelector('[data-priority-status]').textContent = `${count} ${count === 1 ? 'indicador visible' : 'indicadores visibles'}`;
      panel.querySelector('[data-priority-empty]').hidden = count !== 0;
    });
    // Al abrir solo se muestra lo que requiere atención; "Todos" recupera el resto.
    buttons.find(button => button.dataset.priorityFilter === 'pending')?.click();
  }
  const explorer = main.querySelector('[data-process-explorer]');
  if (explorer) {
    const search = explorer.querySelector('#processSearch');
    const favorites = explorer.querySelector('[data-process-favorites]');
    const status = explorer.querySelector('[data-process-status]');
    const modules = [...explorer.querySelectorAll('[data-process-module]')].map(card => ({
      card, details: card.querySelector('details'),
      area: normalize(card.querySelector('[data-process-area]').textContent + ' ' + card.querySelector('[data-process-description]').textContent),
      links: [...card.querySelectorAll('[data-process-link]')].map(link => ({ link, text: normalize(link.textContent), favorite: link.dataset.favorite === 'true' }))
    }));
    let filtering = false;
    const originalOpen = new Map();
    function filter() {
      const terms = normalize(search.value.trim()).split(/\s+/).filter(Boolean);
      const onlyFavorites = favorites.getAttribute('aria-pressed') === 'true';
      const active = terms.length > 0 || onlyFavorites;
      if (active && !filtering) modules.forEach(({ details }) => { if (details) originalOpen.set(details, details.open); });
      let areas = 0, processes = 0;
      for (const item of modules) {
        let count = 0;
        for (const entry of item.links) {
          const matches = terms.every(term => (item.area + ' ' + entry.text).includes(term)) && (!onlyFavorites || entry.favorite);
          entry.link.hidden = !matches;
          if (matches) count++;
        }
        const show = !active || count > 0;
        item.card.hidden = !show;
        if (show) { areas++; processes += count; }
        if (item.details) item.details.open = active ? show : (originalOpen.get(item.details) ?? item.details.open);
      }
      if (!active) originalOpen.clear();
      filtering = active;
      status.textContent = `${areas} ${areas === 1 ? 'área' : 'áreas'} · ${processes} ${processes === 1 ? 'proceso disponible' : 'procesos disponibles'}${onlyFavorites ? ' en favoritos' : ''}`;
      explorer.querySelector('[data-process-empty]').hidden = areas !== 0 || modules.length === 0;
    }
    explorer.querySelector('[data-explorer-controls]').hidden = false;
    status.hidden = false;
    search.addEventListener('input', filter);
    favorites.addEventListener('click', () => { favorites.setAttribute('aria-pressed', String(favorites.getAttribute('aria-pressed') !== 'true')); filter(); });
    explorer.querySelector('[data-process-reset]').addEventListener('click', () => { search.value = ''; favorites.setAttribute('aria-pressed', 'false'); filter(); search.focus(); });
    filter();
  }

  // La vista de presentación conserva su estado durante la sesión de este usuario.
  const user = document.querySelector('meta[name="sigav-user"]')?.content || 'anon';
  const key = 'sigav.presentation.' + user;
  const bar = document.createElement('div');
  bar.className = 'experience-presentation-bar'; bar.hidden = true;
  const copy = document.createElement('div');
  const title = document.createElement('strong'); title.textContent = 'Vista de presentación';
  const hint = document.createElement('small'); hint.textContent = 'Más espacio para explicar los procesos y sus resultados. Pulsa Esc para salir.';
  copy.append(title, hint);
  const exit = document.createElement('button'); exit.type = 'button'; exit.textContent = 'Volver a la vista de trabajo';
  bar.append(copy, exit); main.prepend(bar);
  const toggles = [...document.querySelectorAll('[data-presentation-toggle]')];
  function present(active, restoreFocus = false) {
    document.documentElement.dataset.presentation = String(active);
    bar.hidden = !active;
    document.body.classList.remove('sidebar-open');
    for (const toggle of toggles) {
      toggle.setAttribute('aria-pressed', String(active));
      toggle.setAttribute('aria-label', active ? 'Salir de la vista de presentación' : 'Activar vista de presentación');
      toggle.title = active ? 'Salir de presentación' : 'Vista de presentación';
      const label = toggle.querySelector('.experience-presentation-copy');
      if (label) label.textContent = active ? 'Salir de presentación' : 'Presentar';
    }
    try { sessionStorage.setItem(key, String(active)); } catch { /* Disponible sin almacenamiento. */ }
    if (restoreFocus) toggles[0]?.focus();
  }
  toggles.forEach(toggle => toggle.addEventListener('click', () => present(document.documentElement.dataset.presentation !== 'true')));
  exit.addEventListener('click', () => present(false, true));
  document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && !event.defaultPrevented && !document.querySelector('dialog[open],.modal.show,.dropdown-menu.show') && document.documentElement.dataset.presentation === 'true') present(false, true);
  });
  try { if (sessionStorage.getItem(key) === 'true') present(true); } catch { /* Disponible sin almacenamiento. */ }

  // Índice de lectura construido a partir de las secciones reales del panel.
  const dashboard = main.querySelector('.executive-dashboard');
  if (dashboard && !dashboard.querySelector('.experience-route')) {
    const sections = [...dashboard.querySelectorAll('.dashboard-section,.dashboard-panel,.operational-priorities')]
      .filter(section => section.querySelector('h2') && !section.closest('aside')).slice(0, 7);
    if (sections.length >= 3) {
      const nav = document.createElement('nav'); nav.className = 'experience-section-nav'; nav.setAttribute('aria-label', 'Secciones de esta vista');
      const label = document.createElement('span'); label.textContent = 'En esta vista'; nav.append(label);
      const links = new Map();
      sections.forEach((section, index) => {
        if (!section.id) section.id = 'experience-section-' + index;
        section.classList.add('experience-anchor');
        const heading = section.querySelector('h2');
        const link = document.createElement('a'); link.href = '#' + section.id; link.textContent = heading.textContent;
        link.addEventListener('click', () => { heading.tabIndex = -1; heading.focus({ preventScroll: true }); });
        links.set(section, link); nav.append(link);
      });
      const hero = dashboard.querySelector('.dashboard-hero');
      if (hero) hero.after(nav); else dashboard.prepend(nav);
      if ('IntersectionObserver' in window) {
        const visible = new Set();
        const observer = new IntersectionObserver(entries => {
          for (const entry of entries) { if (entry.isIntersecting) visible.add(entry.target); else visible.delete(entry.target); }
          const first = sections.find(section => visible.has(section));
          for (const [section, link] of links) { if (section === first) link.setAttribute('aria-current', 'location'); else link.removeAttribute('aria-current'); }
        }, { rootMargin: '-90px 0px -25% 0px' });
        sections.forEach(section => observer.observe(section));
      }
    }
  }
})();
