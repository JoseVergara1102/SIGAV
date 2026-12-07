(() => {
  'use strict';
  const template = document.getElementById('navDirectory');
  const dialog = document.getElementById('navCommand');
  if (!template || !dialog) return;
  const input = document.getElementById('navCommandInput');
  const results = document.getElementById('navCommandResults');
  const directory = [...template.content.querySelectorAll('a')];
  const user = document.querySelector('meta[name="sigav-user"]')?.content || 'anon';
  const key = 'sigav.recent.' + user;
  const normalized = text => text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  const read = () => { try { const value = JSON.parse(localStorage.getItem(key) || '[]'); return Array.isArray(value) ? value.filter(id => typeof id === 'string' && directory.some(a => a.dataset.id === id)).slice(0, 8) : []; } catch { return []; } };
  const save = ids => { try { localStorage.setItem(key, JSON.stringify(ids)); } catch { /* Navegación disponible sin almacenamiento local. */ } };
  const path = a => new URL(a.getAttribute('href'), location.href).pathname;
  const moduleCode = document.getElementById('sidebar')?.dataset.module;
  const current = directory.find(a => a.dataset.current === 'true') || directory.find(a => path(a) === location.pathname)
    || directory.filter(a => path(a) !== '/' && location.pathname.startsWith(path(a).replace(/\/Index$/i, '') + '/')).sort((a,b) => path(b).length - path(a).length)[0];
  if (current) save([current.dataset.id, ...read().filter(id => id !== current.dataset.id)].slice(0, 8));
  function recents() {
    const items = read().map(id => directory.find(a => a.dataset.id === id)).filter(a => a && a.dataset.root === moduleCode).slice(0, 8);
    const container = document.getElementById('navRecentLinks'); container.replaceChildren();
    for (const item of items) { const a = document.createElement('a'); a.href = item.getAttribute('href'); a.className = 'sidebar-shortcut'; a.dataset.label = item.querySelector('span').textContent; a.textContent = item.querySelector('span').textContent; container.append(a); }
    const empty = document.querySelector('#navPaneRecent [data-shortcuts-empty]'); if (empty) empty.hidden = items.length !== 0;
    document.dispatchEvent(new Event('sigav:recents')); 
  }
  recents();
  document.getElementById('navClearRecents').addEventListener('click', event => { event.preventDefault(); save(read().filter(id => directory.find(a => a.dataset.id === id)?.dataset.root !== moduleCode)); recents(); });
  let selected = -1, visible = [], opener;
  function highlight(index) {
    selected = index;
    visible.forEach((a, i) => { a.classList.toggle('is-highlighted', i === index); a.setAttribute('aria-selected', String(i === index)); });
    if (visible[index]) { input.setAttribute('aria-activedescendant', visible[index].id); visible[index].scrollIntoView({ block: 'nearest' }); }
    else input.removeAttribute('aria-activedescendant');
  }
  function render() {
    const terms = normalized(input.value.trim()).split(/\s+/).filter(Boolean);
    const recent = read();
    visible = directory.filter(a => terms.every(term => normalized(a.textContent + ' ' + a.dataset.scope).includes(term)))
      .sort((a, b) => (b.dataset.favorite === 'true') - (a.dataset.favorite === 'true') || (recent.includes(b.dataset.id) ? 1 : 0) - (recent.includes(a.dataset.id) ? 1 : 0))
      .slice(0, terms.length ? 60 : (Number(document.getElementById('buscarOpcionesModal')?.dataset.resultados)||10)).map((entry, index) => { const a = entry.cloneNode(true); a.id = 'navResult' + index; a.setAttribute('role', 'option'); a.tabIndex = -1; if (a.dataset.favorite === 'true') a.classList.add('is-favorite'); return a; });
    results.replaceChildren(...visible);
    document.getElementById('navCommandCount').textContent = visible.length === 1 ? '1 acceso disponible' : visible.length + (visible.length === 60 ? '+' : '') + ' accesos disponibles';
    document.getElementById('navCommandEmpty').hidden = visible.length !== 0;
    highlight(visible.length ? 0 : -1);
  }
  function open() { if (dialog.open) return; opener = document.activeElement; input.value = ''; dialog.showModal(); render(); input.focus(); }
  document.querySelectorAll('[data-command-open]').forEach(b => b.addEventListener('click', open));
  document.querySelector('[data-command-close]').addEventListener('click', () => dialog.close());
  dialog.addEventListener('close', () => opener?.focus());
  dialog.addEventListener('click', e => { if (e.target === dialog) { const box = dialog.getBoundingClientRect(); if (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom) dialog.close(); } });
  input.addEventListener('input', render);
  input.addEventListener('keydown', event => {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') { event.preventDefault(); if (visible.length) highlight((selected + (event.key === 'ArrowDown' ? 1 : -1) + visible.length) % visible.length); }
    else if (event.key === 'Enter' && visible[selected]) { event.preventDefault(); visible[selected].click(); }
  });
  document.addEventListener('keydown', event => { if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') { event.preventDefault(); dialog.open ? dialog.close() : open(); } });

})();
