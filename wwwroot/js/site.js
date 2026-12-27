(() => {
  'use strict';
  const root = document.documentElement;
  const write = (key, value) => { try { localStorage.setItem(key, value); } catch { /* Almacenamiento opcional. */ } };
  const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  const themeButton = document.getElementById('themeToggle');
  function updateThemeButton() {
    const dark = root.dataset.bsTheme === 'dark';
    themeButton?.setAttribute('aria-label', dark ? 'Activar tema claro' : 'Activar tema oscuro');
    themeButton?.setAttribute('aria-pressed', String(dark));
  }
  themeButton?.addEventListener('click', () => { root.dataset.bsTheme = root.dataset.bsTheme === 'dark' ? 'light' : 'dark'; write('sigav.theme', root.dataset.bsTheme); updateThemeButton(); });
  updateThemeButton();
  document.addEventListener('input', event => {
    const input = event.target;
    if (!input.matches?.('[data-table-filter]')) return;
    const term = normalize(input.value); for (const row of document.querySelectorAll('#' + input.dataset.tableFilter + ' tbody tr')) row.hidden = !normalize(row.textContent).includes(term);
  });
  const progress = document.querySelector('.page-progress');
  function loading() { if (progress) progress.hidden = false; }
  window.addEventListener('pageshow', () => {
    if (progress) progress.hidden = true;
    document.querySelectorAll('[data-busy]').forEach(b => { b.disabled = false; b.removeAttribute('data-busy'); b.removeAttribute('aria-busy'); });
    document.querySelectorAll('form[data-submitting]').forEach(form => { delete form.dataset.submitting; form.removeAttribute('aria-busy'); });
  });
  document.addEventListener('click', event => {
    const a = event.target.closest('a[href]');
    if (a && !event.defaultPrevented && event.button === 0 && !event.ctrlKey && !event.metaKey && !event.shiftKey && !a.target && !a.hasAttribute('download') && !a.hasAttribute('data-download') && !/\/(?:Exportar(?:Cursos)?|Plantilla|Descargar(?:Documento)?)(?:\/|$)/i.test(a.pathname) && a.origin === location.origin && a.pathname !== location.pathname) loading();
  });
  let pendingForm, pendingButton;
  document.getElementById('confirmAccept')?.addEventListener('click', () => {
    if (!pendingForm) return;
    pendingForm.dataset.confirmed = 'true';
    window.bootstrap.Modal.getInstance(document.getElementById('confirmModal'))?.hide();
    pendingForm.requestSubmit(pendingButton || undefined);
    pendingForm = undefined; pendingButton = undefined;
  });
  document.addEventListener('submit', event => {
    const form = event.target;
    if (event.defaultPrevented) return;
    if (form.dataset.submitting === 'true') { event.preventDefault(); return; }
    const skipValidation = form.noValidate || event.submitter?.formNoValidate;
    if (!skipValidation && (!form.checkValidity() || (window.jQuery && window.jQuery(form).data('validator') && !window.jQuery(form).valid()))) return;
    const confirmation = event.submitter?.dataset.confirm || form.dataset.confirm;
    if (confirmation && form.dataset.confirmed !== 'true' && window.bootstrap) {
      event.preventDefault(); pendingForm = form; pendingButton = event.submitter;
      document.getElementById('confirmText').textContent = confirmation;
      window.bootstrap.Modal.getOrCreateInstance(document.getElementById('confirmModal')).show(); return;
    }
    delete form.dataset.confirmed;
    const submitter = event.submitter;
    const target = submitter?.getAttribute('formtarget') ?? form.getAttribute('target') ?? '';
    const action = new URL(submitter?.getAttribute('formaction') || form.action || location.href, location.href);
    const download = submitter?.hasAttribute('data-download') || form.hasAttribute('data-download') || /\/(?:Exportar(?:Cursos)?|Plantilla|Descargar(?:Documento)?)(?:\/|$)/i.test(action.pathname);
    if (download || (target && target.toLowerCase() !== '_self')) return;
    if (form.method.toLowerCase() === 'post') form.dataset.submitting = 'true';
    setTimeout(() => {
      if (event.defaultPrevented) { delete form.dataset.submitting; return; }
      if (form.dataset.submitting === 'true') form.setAttribute('aria-busy', 'true');
      loading(); const button = event.submitter;
      if (button && !button.name) { button.disabled = true; button.dataset.busy = 'true'; button.setAttribute('aria-busy', 'true'); }
    }, 0);
  });
})();

