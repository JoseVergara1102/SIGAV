(() => {
  'use strict';
  function related(form, parentSelector, childSelector, attribute) {
    const parent = form.querySelector(parentSelector), child = form.querySelector(childSelector);
    if (!parent || !child) return;
    const options = [...child.options].map(o => o.cloneNode(true));
    function refresh() {
      const value = child.value;
      const filtered = options.filter(o => !o.value || o.dataset[attribute] === parent.value).map(o => o.cloneNode(true));
      child.replaceChildren(...filtered);
      if (filtered.some(o => o.value === value)) child.value = value;
      else child.value = filtered.some(o => !o.value) ? '' : filtered[0]?.value || '';
    }
    parent.addEventListener('change', refresh); refresh();
  }
  document.querySelectorAll('[data-ticket-form]').forEach(form => {
    related(form, '[data-ticket-area]', '[data-ticket-category]', 'area');
    related(form, '[data-ticket-area]', '[data-ticket-agent]', 'area');
    related(form, '[data-ticket-sede]', '[data-ticket-dependencia]', 'sede');
    if (!form.hasAttribute('data-ticket-solicitud')) return;
    const area = form.querySelector('[data-ticket-area]');
    const categoria = form.querySelector('[data-ticket-category]');
    const sede = form.querySelector('[data-ticket-sede]');
    const dependencia = form.querySelector('[data-ticket-dependencia]');
    function contexto() {
      const a = area.selectedOptions[0];
      const th = a?.dataset.codigo === 'TH';
      const automatico = ['TH', 'SIS'].includes(a?.dataset.codigo);
      if (automatico) {
        sede.value = a.dataset.sede || '';
        sede.dispatchEvent(new Event('change'));
        dependencia.value = a.dataset.dependencia || '';
      }
      sede.disabled = automatico;
      dependencia.disabled = automatico;
      form.querySelector('[data-ticket-dependencia-ayuda]').textContent = automatico
        ? (a.dataset.dependencia ? 'La dependencia y la sede corresponden al área de atención seleccionada.' : 'El área necesita una dependencia vinculada en Configuración / Mesa de servicio.')
        : 'Selecciona la sede y dependencia de atención.';
      form.querySelector('[data-ticket-referencia]').hidden = th;
      const c = categoria.selectedOptions[0];
      form.querySelector('[data-ticket-contexto]').hidden = !th;
      form.querySelector('[data-ticket-ayuda]').textContent = c?.dataset.ayuda || 'Selecciona el servicio laboral que necesitas.';
      form.querySelector('[data-ticket-contexto-titulo]').textContent = c?.value ? c.textContent : 'Solicitud de Talento Humano';
      form.querySelectorAll('[data-ticket-campo]').forEach(bloque => {
        const visible = th && c?.dataset[bloque.dataset.ticketCampo] === 'true';
        bloque.hidden = !visible;
        bloque.querySelectorAll('input').forEach(input => { input.disabled = !visible; input.required = visible && bloque.dataset.ticketCampo !== 'documento'; });
      });
      const titulo = form.querySelector('[name="Entrada.Titulo"]');
      titulo.placeholder = th ? 'Ejemplo: solicitud de certificado laboral' : 'Ejemplo: no puedo ingresar al aplicativo de citas';
    }
    area.addEventListener('change', contexto);
    categoria.addEventListener('change', contexto);
    contexto();
  });
})();
