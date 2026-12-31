// Reduce la carga visual sin quitar funciones: agrupa acciones secundarias y pliega notas largas.
// Mueve los controles originales, por lo que conservan enlaces, permisos, tokens y confirmaciones.
(() => {
  'use strict';
  const main = document.getElementById('mainContent');
  if (!main) return;
  const variants = /^btn(-.*)?$/;
  function menu(controls, label) {
    const box = document.createElement('div'); box.className = 'dropdown';
    const button = document.createElement('button');
    button.type = 'button'; button.className = 'btn btn-sm btn-outline-secondary dropdown-toggle'; button.textContent = label;
    button.setAttribute('aria-expanded', 'false');
    const list = document.createElement('div'); list.className = 'dropdown-menu dropdown-menu-end';
    for (const control of controls) {
      const target = control.matches('form') ? control.querySelector('.btn') : control;
      const danger = target.classList.contains('btn-outline-danger') || target.classList.contains('btn-danger');
      [...target.classList].filter(name => variants.test(name)).forEach(name => target.classList.remove(name));
      target.classList.add('dropdown-item'); if (danger) target.classList.add('is-danger');
      if (control.matches('form')) control.className = 'menu-form';
      list.append(control);
    }
    box.append(button, list);
    // La posición fija evita que el menú quede recortado dentro de las tablas.
    const instance = new bootstrap.Dropdown(button, { popperConfig: config => ({ ...config, strategy: 'fixed' }) });
    button.addEventListener('click', () => instance.toggle());
    return box;
  }
  // Controles simples de un contenedor; null si hay algo que no conviene mover.
  function controlsOf(container) {
    if (container.querySelector('[data-sin-menu],select,textarea,details,.dropdown,input:not([type=hidden])')) return null;
    const controls = [...container.querySelectorAll('.btn')].map(button => button.closest('form') && container.contains(button.closest('form')) ? button.closest('form') : button);
    if (new Set(controls).size !== controls.length) return null;
    return controls;
  }
  function realzarContenido() {
  if (window.bootstrap?.Dropdown) {
    for (const cell of main.querySelectorAll('.table > tbody > tr > td:last-child')) {
      const controls = controlsOf(cell);
      if (!controls || controls.length < 3) continue;
      const wrap = document.createElement('div'); wrap.className = 'row-actions';
      // Las acciones marcadas con data-visible quedan a la vista; sin ellas, la primera.
      const marked = controls.filter(c => c.matches('[data-visible]')), shown = marked.length ? marked : controls.slice(0, 1);
      const rest = controls.filter(c => !shown.includes(c));
      wrap.append(...shown);
      if (rest.length) {
        const more = menu(rest, 'Más'), icon = shown.find(c => c.matches('.nm-icono'))?.querySelector('svg');
        if (icon) {
          const toggle = more.firstChild, svg = icon.cloneNode(true), use = svg.querySelector('use');
          use.setAttribute('href', use.getAttribute('href').replace(/#.*$/, '#ellipsis'));
          toggle.className = 'btn nm-icono'; toggle.setAttribute('aria-label', 'Más acciones'); toggle.dataset.consejo = 'Más acciones'; toggle.replaceChildren(svg);
        }
        wrap.append(more);
      }
      for (const child of [...cell.children]) if (!child.textContent.trim() && !child.querySelector('img,svg,input')) child.remove();
      cell.append(wrap);
    }
    for (const group of main.querySelectorAll('.page-heading > .th-actions, .page-heading > .d-flex, .page-heading > .af-actions')) {
      const controls = controlsOf(group);
      if (!controls || controls.length < 4) continue;
      const main_ = controls.filter(c => c.matches('.btn-primary') || c.querySelector?.('.btn-primary'));
      const rest = controls.filter(c => !main_.includes(c));
      if (!main_.length || rest.length < 2) continue;
      group.prepend(menu(rest, 'Más opciones'));
      group.querySelectorAll('.th-report-actions').forEach(empty => { if (!empty.children.length) empty.remove(); });
    }
  }
  for (const note of main.querySelectorAll('p.insight-caption, p.systems-caption')) {
    if (note.closest('.nota-calculo')) continue;
    if (note.textContent.trim().length < 90) continue;
    const details = document.createElement('details'); details.className = 'nota-calculo';
    const summary = document.createElement('summary'); summary.textContent = 'Sobre estos datos';
    note.replaceWith(details); details.append(summary, note);
  }
  }
  realzarContenido();
  document.addEventListener('sigav:content-updated', realzarContenido);
  // Un enlace interno puede apuntar a contenido plegado.
  function reveal(hash) {
    if (hash.length < 2) return;
    const target = document.getElementById(decodeURIComponent(hash.slice(1)));
    for (let d = target?.closest('details'); d; d = d.parentElement?.closest('details')) d.open = true;
    return target;
  }
  document.addEventListener('click', event => { const link = event.target.closest?.('a[href^="#"]'); if (link) reveal(link.getAttribute('href')); });
  if (location.hash) reveal(location.hash)?.scrollIntoView();
  // Menú lateral: una categoría abierta a la vez en cada nivel.
  const search = document.getElementById('moduleSearch');
  document.querySelectorAll('#institutionalMenu .nav-group > summary').forEach(summary => summary.addEventListener('click', () => {
    const group = summary.parentElement;
    if (group.open || search?.value) return;
    for (const item of group.closest('ul').children) {
      const other = item.querySelector(':scope > .nav-group');
      if (other && other !== group) other.open = false;
    }
  }));
})();
