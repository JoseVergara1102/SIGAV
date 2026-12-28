// Calendario de mantenimientos (resumen, arrastrar para reprogramar) y programación de varios equipos.
// Los eventos se escuchan en el documento porque la búsqueda en vivo reemplaza el contenido de la página.
(() => {
  'use strict';
  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));
  let arrastrada;

  const fechaTexto = iso => { const [a, m, d] = iso.split('-').map(Number); return new Date(a, m - 1, d).toLocaleDateString('es-CO', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }); };
  function abrirOrden(evento, nuevaFecha) {
    const modal = $('#mtOrdenModal'); if (!modal || !window.bootstrap) return false;
    const datos = { ...evento.dataset, fechaTexto: fechaTexto(evento.dataset.fecha) };
    for (const campo of $$('[data-mt]', modal)) campo.textContent = datos[campo.dataset.mt] || '';
    $('[data-mt-abrir]', modal).href = evento.href;
    const form = $('[data-mt-reprogramar]', modal);
    if (form) {
      form.hidden = datos.movible !== 'true';
      form.elements.id.value = datos.mtOrden; form.elements.version.value = datos.version;
      form.elements.fecha.value = nuevaFecha || (datos.fecha >= form.elements.fecha.min ? datos.fecha : form.elements.fecha.min);
      form.elements.motivo.value = ''; $('[data-mt-regresar]', form).value = location.pathname + location.search;
    }
    if (nuevaFecha && form) modal.addEventListener('shown.bs.modal', () => form.elements.motivo.focus(), { once: true });
    window.bootstrap.Modal.getOrCreateInstance(modal).show();
    return true;
  }
  document.addEventListener('click', event => {
    const evento = event.target.closest?.('[data-mt-orden]');
    if (evento && event.button === 0 && !event.ctrlKey && !event.metaKey && !event.shiftKey && abrirOrden(evento)) event.preventDefault();
  }, true);

  const limpiar = () => { $$('.mt-day.is-drop').forEach(dia => dia.classList.remove('is-drop')); };
  const destino = event => { const dia = event.target.closest?.('[data-mt-dia][data-futuro=true]'); return arrastrada && dia && dia.dataset.mtDia !== arrastrada.dataset.fecha ? dia : null; };
  document.addEventListener('dragstart', event => {
    const evento = event.target.closest?.('[data-mt-orden][data-movible=true]'); if (!evento) return;
    arrastrada = evento; evento.classList.add('is-dragging'); event.dataTransfer.effectAllowed = 'move'; event.dataTransfer.setData('text/plain', evento.dataset.codigo);
  });
  document.addEventListener('dragover', event => { const dia = destino(event); if (!dia) { if (arrastrada) limpiar(); return; } event.preventDefault(); if (!dia.classList.contains('is-drop')) { limpiar(); dia.classList.add('is-drop'); } });
  document.addEventListener('drop', event => { const dia = destino(event); if (!dia) return; event.preventDefault(); abrirOrden(arrastrada, dia.dataset.mtDia); });
  document.addEventListener('dragend', () => { limpiar(); arrastrada?.classList.remove('is-dragging'); arrastrada = undefined; });

  const masiva = $('#masivaForm'); if (!masiva) return;
  const filas = $$('#mtEquipos tbody tr'), maximo = Number(masiva.dataset.maximo);
  const normalizar = texto => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('es');
  const textos = new Map(filas.map(fila => [fila, normalizar(fila.textContent)]));
  const casillas = $$('#mtEquipos input[type=checkbox]');
  function contar() {
    const total = casillas.filter(casilla => casilla.checked).length;
    $('[data-mt-contador]').textContent = `${total} ${total === 1 ? 'equipo elegido' : 'equipos elegidos'}${total > maximo ? ` · máximo ${maximo}` : ''}`;
    $('[data-mt-previa]').disabled = total === 0 || total > maximo;
  }
  function filtrar() {
    const valor = clave => $(`[data-mt-filtro=${clave}]`).value; const texto = normalizar(valor('texto').trim()); let visibles = 0;
    for (const fila of filas) { fila.hidden = !(textos.get(fila).includes(texto) && ['ubicacion', 'categoria', 'situacion'].every(clave => !valor(clave) || fila.dataset[clave] === valor(clave))); if (!fila.hidden) visibles++; }
    $('[data-mt-vacio]').hidden = visibles > 0;
  }
  // Lo confirmado debe ser lo que se vio: cualquier cambio obliga a repetir la vista previa.
  function cambio() { const boton = $('[data-mt-confirmar]'); if (boton) { boton.disabled = true; $('[data-mt-cambio]').hidden = false; } }
  function plan() { const activo = $('[data-mt-plan]').checked; for (const campo of $$('[data-mt-plan-campo]')) { campo.hidden = !activo; $('input', campo).required = activo; } }
  masiva.addEventListener('input', event => { if (event.target.matches('[data-mt-filtro]')) filtrar(); else { cambio(); contar(); plan(); } });
  for (const boton of $$('[data-mt-marcar]')) boton.addEventListener('click', () => { for (const fila of filas) { const casilla = $('input', fila); if (!fila.hidden && !casilla.disabled) casilla.checked = boton.dataset.mtMarcar === 'true'; } cambio(); contar(); });
  filtrar(); contar(); plan();
})();
