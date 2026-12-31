(() => {
  'use strict';
  const sidebar = document.getElementById('sidebar');
  if (!sidebar) return;
  const root = document.documentElement;
  const workspace = document.querySelector('.app-workspace');
  const toggle = document.getElementById('sidebarToggle');
  const search = document.getElementById('moduleSearch');
  const scroll = sidebar.querySelector('.sidebar-scroll');
  const desktop = matchMedia('(min-width: 992px)');
  const user = document.querySelector('meta[name="sigav-user"]')?.content || 'anon';
  const moduleCode = sidebar.dataset.module || 'inicio';
  const stateKey = 'sigav.sidebar.' + user;
  const branchKey = 'sigav.branches.' + user;
  const tabKey = 'sigav.nav.tab.' + user + '.' + moduleCode;
  const scrollKey = 'sigav.nav.scroll.' + user + '.' + moduleCode;
  const read = (key, fallback) => { try { return localStorage.getItem(key) ?? fallback; } catch { return fallback; } };
  const write = (key, value) => { try { localStorage.setItem(key, value); } catch { /* Preferencias opcionales. */ } };
  const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  let returnFocus, branchesBeforeSearch, restoring = true;
  function expanded(value) {
    root.dataset.sidebar = value ? 'expanded' : 'collapsed';
    toggle?.setAttribute('aria-expanded', String(value));
    toggle?.setAttribute('aria-label', value ? 'Contraer el menú a iconos' : 'Expandir el menú');
    sidebar.classList.remove('is-peeking');
  }
  function closeMobile(restoreFocus = true) {
    document.body.classList.remove('sidebar-open');
    workspace.inert = false;
    if (!desktop.matches) { sidebar.inert = true; toggle?.setAttribute('aria-expanded', 'false'); }
    if (restoreFocus && returnFocus?.isConnected) returnFocus.focus();
  }
  function openMobile() {
    returnFocus = document.activeElement;
    expanded(true); sidebar.inert = false; workspace.inert = true;
    document.body.classList.add('sidebar-open'); toggle?.setAttribute('aria-expanded', 'true');
    sidebar.querySelector('.sidebar-close').focus();
  }
  function resize() {
    const focusWasInSidebar = sidebar.contains(document.activeElement);
    toggle?.setAttribute('aria-controls', 'sidebar');
    closeMobile(false);
    if (desktop.matches) { sidebar.inert = false; expanded(read(stateKey, 'expanded') !== 'collapsed'); }
    else { expanded(true); sidebar.inert = true; toggle?.setAttribute('aria-expanded', 'false'); if (focusWasInSidebar) toggle?.focus(); }
  }
  // Menú contraído: elegir un grupo lo muestra por encima del contenido, sin cambiar la preferencia.
  const collapsed = () => desktop.matches && root.dataset.sidebar === 'collapsed' && !sidebar.classList.contains('is-peeking');
  function endPeek(restoreFocus) {
    if (!sidebar.classList.contains('is-peeking')) return;
    sidebar.classList.remove('is-peeking'); if (restoreFocus) returnFocus?.focus();
  }
  sidebar.addEventListener('click', event => {
    const summary = event.target.closest('.nav-group > summary');
    if (!summary || !collapsed()) return;
    event.preventDefault(); returnFocus = summary; sidebar.classList.add('is-peeking'); selectTab('functions');
    restoring = true; summary.parentElement.open = true; requestAnimationFrame(() => { restoring = false; summary.scrollIntoView({ block: 'nearest' }); });
  }, true);
  document.addEventListener('pointerdown', event => { if (!sidebar.contains(event.target)) endPeek(false); });
  sidebar.addEventListener('focusout', event => { if (event.relatedTarget && !sidebar.contains(event.relatedTarget)) endPeek(false); });
  toggle?.addEventListener('click', () => {
    if (desktop.matches) {
      const value = root.dataset.sidebar === 'collapsed';
      expanded(value); write(stateKey, value ? 'expanded' : 'collapsed');
    } else if (document.body.classList.contains('sidebar-open')) closeMobile(); else openMobile();
  });
  sidebar.querySelector('.sidebar-close').addEventListener('click', () => closeMobile());
  document.querySelector('.sidebar-overlay').addEventListener('click', () => closeMobile());
  desktop.addEventListener('change', resize); resize();
  const groups = [...sidebar.querySelectorAll('.nav-group')];
  let saved = {}; try { const data = JSON.parse(read(branchKey, '{}')); if (data && typeof data === 'object' && !Array.isArray(data)) saved = data; } catch { /* Estado anterior inválido. */ }
  groups.forEach(group => {
    group.open = group.classList.contains('has-current') || (Object.hasOwn(saved, group.dataset.node) ? !!saved[group.dataset.node] : group.open);
    group.addEventListener('toggle', () => {
      if (restoring || search.value) return;
      saved[group.dataset.node] = group.open;
      write(branchKey, JSON.stringify(saved));
    });
  });
  function filter() {
    const term = normalize(search.value.trim());
    if (term && !branchesBeforeSearch) branchesBeforeSearch = new Map(groups.map(g => [g, g.open]));
    function visit(node, inherited = false) {
      const match = inherited || normalize(node.dataset.label || '').includes(term);
      const group = node.querySelector(':scope > details');
      const children = group ? [...group.querySelectorAll(':scope > ul > .nav-node')] : [];
      const matches = children.map(n => visit(n, match));
      const visible = !term || match || matches.some(Boolean); node.hidden = !visible;
      if (group && term && visible) group.open = true;
      return visible;
    }
    const matches = [...document.querySelectorAll('#institutionalMenu > .nav-node')].map(n => visit(n));
    document.getElementById('noModules').hidden = !term || matches.some(Boolean);
    for (const pane of sidebar.querySelectorAll('[data-nav-pane]:not([data-nav-pane=functions])')) {
      const shortcuts = [...pane.querySelectorAll('.sidebar-shortcut')];
      shortcuts.forEach(a => { a.hidden = !!term && !normalize(a.dataset.label || a.textContent).includes(term); });
      const empty = pane.querySelector('[data-shortcuts-empty]');
      if (empty) empty.hidden = shortcuts.some(a => !a.hidden);
    }
    if (!term && branchesBeforeSearch) { for (const [g, open] of branchesBeforeSearch) g.open = open || g.classList.contains('has-current'); branchesBeforeSearch = undefined; }
  }
  search.addEventListener('input', filter);
  document.addEventListener('sigav:recents', filter);
  const tabs = [...sidebar.querySelectorAll('[data-nav-tab]')];
  function selectTab(name, focus = false) {
    if (!tabs.some(t => t.dataset.navTab === name)) name = 'functions';
    tabs.forEach(t => { const selected = t.dataset.navTab === name; t.setAttribute('aria-selected', String(selected)); t.tabIndex = selected ? 0 : -1; if (focus && selected) t.focus(); });
    sidebar.querySelectorAll('[data-nav-pane]').forEach(p => { p.hidden = p.dataset.navPane !== name; });
    write(tabKey, name); filter();
  }
  tabs.forEach((tab, index) => {
    tab.addEventListener('click', () => selectTab(tab.dataset.navTab));
    tab.addEventListener('keydown', event => {
      const next = event.key === 'ArrowRight' ? (index + 1) % tabs.length : event.key === 'ArrowLeft' ? (index + tabs.length - 1) % tabs.length : event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : -1;
      if (next >= 0) { event.preventDefault(); selectTab(tabs[next].dataset.navTab, true); }
    });
  });
  selectTab(read(tabKey, 'functions'));
  function saveScroll() { try { sessionStorage.setItem(scrollKey, String(scroll.scrollTop)); } catch { /* Estado efímero. */ } }
  let scrollTimer;
  scroll.addEventListener('scroll', () => { clearTimeout(scrollTimer); scrollTimer = setTimeout(saveScroll, 120); }, { passive: true });
  window.addEventListener('pagehide', saveScroll);
  requestAnimationFrame(() => {
    try { const y = Number(sessionStorage.getItem(scrollKey)); if (Number.isFinite(y)) scroll.scrollTop = Math.max(0, y); } catch { /* Posición inicial. */ }
    const current = sidebar.querySelector('#institutionalMenu [aria-current=page]');
    if (current?.getClientRects().length) { const a = current.getBoundingClientRect(), b = scroll.getBoundingClientRect(); if (a.top < b.top) scroll.scrollTop -= b.top - a.top + 12; else if (a.bottom > b.bottom) scroll.scrollTop += a.bottom - b.bottom + 12; }
    restoring = false;
  });
  // Escape cierra primero el selector de módulos y, si ya está cerrado, el menú.
  let selectorAbierto = false;
  document.addEventListener('keydown', () => { selectorAbierto = !!sidebar.querySelector('.module-switch-menu.show'); }, true);
  document.addEventListener('keydown', event => {
    if (document.querySelector('dialog[open]')) return;
    if (event.key === 'Escape' && !selectorAbierto) endPeek(true);
    if (event.key === 'Escape' && !selectorAbierto && !desktop.matches && document.body.classList.contains('sidebar-open')) closeMobile();
    if (event.key === '/' && !event.ctrlKey && !event.metaKey && !/INPUT|TEXTAREA|SELECT/.test(document.activeElement?.tagName || '') && !document.activeElement?.isContentEditable) {
      event.preventDefault(); if (desktop.matches) { expanded(true); write(stateKey, 'expanded'); } else if (!document.body.classList.contains('sidebar-open')) openMobile(); search.focus();
    }
    if (event.key === 'Tab' && document.body.classList.contains('sidebar-open')) {
      const targets = [...sidebar.querySelectorAll('a[href],button,input,summary,[tabindex="0"]')].filter(el => el.getClientRects().length && !el.closest('[hidden]') && !el.disabled && el.tabIndex >= 0);
      const first = targets[0], last = targets.at(-1);
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
    }
  });
})();
