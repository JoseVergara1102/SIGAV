(() => {
  'use strict';
  const form = document.querySelector('[data-th-editor]');
  const modalElement = document.getElementById('thAdminModal');
  if (!form || !modalElement || !window.bootstrap) return;
  const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
  const search = document.getElementById('thAdminBusqueda');
  const results = document.getElementById('thAdminResultados');
  const status = document.getElementById('thAdminEstado');
  const previous = document.getElementById('thAdminAnterior');
  const next = document.getElementById('thAdminSiguiente');
  let field = '', page = 1, pending, timer, sequence = 0;
  const input = name => form.querySelector(`[data-rel-value="${name}"]`);
  const display = name => form.querySelector(`[data-rel-text="${name}"]`);
  const value = name => form.elements.namedItem(`valores[${name}]`)?.value || '';
  async function load() {
    pending?.abort(); pending = new AbortController(); const request = ++sequence;
    status.textContent = 'Buscando…'; results.replaceChildren(); previous.disabled = next.disabled = true;
    const url = new URL(form.dataset.buscar, location.origin);
    url.searchParams.set('tipo', form.dataset.reemplazo || form.dataset.tipo);
    url.searchParams.set('id', form.dataset.id);url.searchParams.set('campo', field);
    url.searchParams.set('q', search.value.trim());url.searchParams.set('pagina', page);
    if (field === 'UsuarioId' && form.dataset.tipo === 'ThEmpleado') {
      url.searchParams.set('tipoIdentificacionId', value('TipoIdentificacionId'));
      url.searchParams.set('numeroIdentificacion', value('NumeroIdentificacion'));
    }
    try {
      const response = await fetch(url, { signal: pending.signal, headers: { Accept: 'application/json' } });
      if (!response.ok || response.redirected) throw new Error('No fue posible consultar los registros.');
      const data = await response.json();if (request !== sequence) return;
      const items = (data.items || data.registros || []).filter(x => !form.dataset.reemplazo || String(x.id) !== form.dataset.id);
      for (const item of items) {
        const button = document.createElement('button');button.type = 'button';button.className = 'list-group-item list-group-item-action text-break';
        button.textContent = item.texto;button.addEventListener('click', () => { input(field).value = item.id;display(field).value = item.texto;modal.hide(); });results.append(button);
      }
      status.textContent = items.length ? '' : 'No se encontraron coincidencias.';
      document.getElementById('thAdminPagina').textContent = `Página ${page}`;
      previous.disabled = page <= 1;next.disabled = !(data.hayMas || data.mas);
    } catch (error) { if (error.name !== 'AbortError' && request === sequence) status.textContent = error.message; }
  }
  form.addEventListener('click', event => {
    const open = event.target.closest('[data-rel-open]');const clear = event.target.closest('[data-rel-clear]');
    if (clear) { input(clear.dataset.relClear).value = '';display(clear.dataset.relClear).value = 'Sin vincular'; }
    if (open) { field = open.dataset.relOpen;page = 1;search.value = '';modal.show();load(); }
  });
  modalElement.addEventListener('shown.bs.modal', () => search.focus());
  modalElement.addEventListener('hidden.bs.modal', () => { pending?.abort();sequence++;clearTimeout(timer); });
  search.addEventListener('input', () => { clearTimeout(timer);timer = setTimeout(() => { page = 1;load(); }, 250); });
  previous.addEventListener('click', () => { page--;load(); });next.addEventListener('click', () => { page++;load(); });
})();
