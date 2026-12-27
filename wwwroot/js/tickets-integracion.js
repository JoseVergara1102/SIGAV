(() => {
  'use strict';
  document.querySelectorAll('[data-ticket-equipo]').forEach(form => {
    const input = form.querySelector('[data-equipo-buscar]');
    const equipos = form.querySelector('[data-equipo-resultados]');
    const ordenes = form.querySelector('[data-equipo-ordenes]');
    const mensaje = form.querySelector('[data-equipo-mensaje]');
    const boton = form.querySelector('[data-equipo-enviar]');
    let revision = 0, ordenRevision = 0, timer, busqueda;
    const limpiarOrden = () => { ordenes.replaceChildren(new Option('Vincular solo el activo', '')); };
    async function consultar(url, signal) {
      const response = await fetch(url, { credentials: 'same-origin', cache: 'no-store', signal, headers: { Accept: 'application/json' } });
      if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) throw new Error('Consulta no disponible');
      return response.json();
    }
    input.addEventListener('input', () => {
      clearTimeout(timer); busqueda?.abort(); const actual = ++revision; ++ordenRevision;
      equipos.replaceChildren(new Option('Selecciona un activo', '')); limpiarOrden(); boton.disabled = true;
      const texto = input.value.trim();
      if (texto.length < 2) { mensaje.textContent = 'Escribe al menos dos caracteres.'; return; }
      mensaje.textContent = 'Buscando activos del área…';
      timer = setTimeout(async () => {
        busqueda = new AbortController();
        try {
          const url = new URL(form.dataset.buscarUrl, location.origin); url.searchParams.set('buscar', texto);
          const filas = await consultar(url, busqueda.signal); if (actual !== revision) return;
          filas.forEach(e => equipos.add(new Option(e.texto, e.id)));
          mensaje.textContent = filas.length ? 'Selecciona el activo que corresponde al caso.' : 'No hay activos disponibles con esos datos en esta área.';
        } catch (e) { if (e.name !== 'AbortError' && actual === revision) mensaje.textContent = 'No se pudo consultar. Revisa tu sesión y vuelve a buscar.'; }
      }, 250);
    });
    // El activo indicado al radicar se consulta al abrir la sección, sin digitarlo de nuevo.
    form.closest('details')?.addEventListener('toggle', () => { if (input.value.trim().length >= 2 && equipos.options.length < 2) input.dispatchEvent(new Event('input')); }, { once: true });
    equipos.addEventListener('change', async () => {
      const actual = ++ordenRevision; limpiarOrden(); boton.disabled = true;
      if (!equipos.value) return;
      ordenes.disabled = true; mensaje.textContent = 'Consultando órdenes del activo…';
      try {
        const url = new URL(form.dataset.ordenesUrl, location.origin); url.searchParams.set('equipoId', equipos.value);
        const filas = await consultar(url); if (actual !== ordenRevision) return;
        filas.forEach(o => ordenes.add(new Option(o.texto, o.id)));
        boton.disabled = false; mensaje.textContent = filas.length ? 'Puedes asociar una orden vigente o vincular solo el activo.' : 'Sin órdenes vigentes. Después de vincular el activo puedes crear una orden.';
      } catch { if (actual === ordenRevision) mensaje.textContent = 'No se pudieron consultar las órdenes. Selecciona nuevamente el activo.'; }
      finally { if (actual === ordenRevision) ordenes.disabled = false; }
    });
  });
})();
