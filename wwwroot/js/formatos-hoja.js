// Diligenciamiento de los formatos de Sistemas: elegir una persona, un equipo o un proveedor llena lo que ya se conoce de él.
(() => {
  const fuente = document.getElementById('hojaDatos'), form = fuente?.closest('form'); if (!form) return;
  const datos = JSON.parse(fuente.textContent), listas = { personas: datos.personas, proveedores: datos.proveedores };
  const texto = (...x) => x.filter(Boolean).join(' · ');
  const llenarLista = (id, filas, valor, etiqueta) => document.getElementById(id)?.append(...filas.map(f => { const o = document.createElement('option'); o.value = valor(f); o.label = etiqueta(f); return o; }));
  const claveEquipo = e => `${e.codigo} · ${e.nombre}`;
  llenarLista('dl-personas', datos.personas, p => p.nombre, p => texto(`${p.tipoId || ''} ${p.numero || ''}`.trim(), p.cargo));
  llenarLista('dl-proveedores', datos.proveedores, p => p.nombre, p => p.nit || '');
  llenarLista('dl-equipos', datos.equipos, claveEquipo, e => texto(e.marcaModelo, e.serie, e.area));
  let cambios = false; const campo = k => form.elements[`Datos[${k}]`];
  const poner = (el, v) => {
    if (!el || el instanceof RadioNodeList) return;
    if (el instanceof HTMLSelectElement && v && ![...el.options].some(o => o.value === v)) el.add(new Option(v, v), el.options[1] || null);
    el.value = v; el.dispatchEvent(new Event('input', { bubbles: true }));
  };
  // Quien genera el formato firma con su usuario y su rol. En una devolución de equipos Sistemas pasa a recibir.
  const firmado = el => !!el && !(el instanceof RadioNodeList) && 'firma' in el.dataset, pareja = { recibe: 'entrega', 'recibe-cargo': 'entrega-cargo' };
  const firmar = (el, si) => { el.classList.toggle('hf-firmado', si); el.toggleAttribute('data-firma', si); el.toggleAttribute('readonly', si); if (si) el.tabIndex = -1; else el.removeAttribute('tabindex'); };
  if (campo('movimiento') && campo('entrega')) campo('movimiento').addEventListener('change', e => {
    const devuelve = e.target.value === 'DEVOLUCIÓN'; if (firmado(campo('recibe')) === devuelve) return;
    for (const [r, n] of Object.entries(pareja)) { const a = campo(r), b = campo(n), va = a.value, vb = b.value; firmar(a, devuelve); firmar(b, !devuelve); a.toggleAttribute('data-titular', r === 'recibe' && !devuelve); b.toggleAttribute('data-titular', r === 'recibe' && devuelve); for (const [el, v] of [[a, vb], [b, va]]) { if (el instanceof HTMLSelectElement && v && ![...el.options].some(o => o.value === v)) el.add(new Option(v, v)); el.value = v; } }
  });
  const rellenar = (fila, mapa) => mapa.split(',').forEach(par => { let [de, a] = par.split(':'); if (firmado(campo(a))) { a = pareja[a]; if (!a) return; } poner(campo(a), fila[de] ?? ''); });
  const buscarEquipo = v => datos.equipos.find(e => claveEquipo(e) === v);

  // Cuadrículas: cada fila se guarda en una línea y las celdas se separan con «|».
  const filas = k => [...form.querySelectorAll(`[data-fila="${k}"]`)], celdas = tr => [...tr.querySelectorAll('[data-tabla]')].sort((a, b) => a.dataset.col - b.dataset.col);
  const guardar = k => { const a = form.querySelector(`[data-cuadricula="${k}"]`); a.value = filas(k).map(tr => celdas(tr).map(c => c.value.replaceAll('|', '/').replace(/\s+/g, ' ').trim())).filter(f => f.some(Boolean)).map(f => f.join(' | ')).join('\n'); return a; };
  const numerar = k => filas(k).forEach((tr, n) => { const i = tr.querySelector('[data-item]'); if (i) i.textContent = n + 1; });
  const agregar = k => { const todas = filas(k), nueva = todas.at(-1).cloneNode(true); celdas(nueva).forEach(c => { c.value = ''; }); todas.at(-1).after(nueva); numerar(k); return nueva; };
  const vacia = tr => celdas(tr).every(c => !c.value.trim());
  const escribir = (tr, valores) => celdas(tr).forEach((c, i) => { if (valores[i] !== undefined) { if (c instanceof HTMLSelectElement && valores[i] && ![...c.options].some(o => o.value === valores[i])) c.add(new Option(valores[i], valores[i])); c.value = valores[i] ?? ''; } });
  const filaEquipo = e => [e.nombre, e.tipo, e.marcaModelo, e.serie, e.disco, e.ram, e.procesador, e.sistemaOperativo, e.mac, e.ip, e.area, e.codigo, e.responsable, e.monitorMarca, e.monitorSerie, undefined, e.area].map((v, i) => i === 15 ? undefined : v ?? '');
  // Otras cuadrículas dicen qué dato del equipo lleva cada columna.
  const columnasEquipo = k => form.querySelector(`[data-cuadricula="${k}"]`)?.dataset.columnasEquipo?.split(','), filaDe = (k, e) => columnasEquipo(k)?.map(d => d ? e[d] ?? '' : undefined) ?? (k === 'direcciones' ? filaRed(e) : filaEquipo(e));
  const filaRed = e => [undefined, e.nombre, e.area ?? '', e.responsable ?? ''];

  const numero = v => { const n = Number(v); return v !== '' && Number.isFinite(n) ? n : 0; }, redondo = n => String(Math.round((n + Number.EPSILON) * 100) / 100);
  const calcular = () => {
    if (!campo('neto')) return; let sub = 0, iva = 0;
    filas('items').forEach(tr => { const c = celdas(tr), total = numero(c[2].value) * numero(c[3].value); sub += total; iva += total * numero(c[4].value) / 100; c[5].value = total ? redondo(total) : ''; });
    const desc = numero(campo('descuento').value); if (sub) iva *= (sub - desc) / sub;
    campo('subtotal').value = redondo(sub); campo('iva').value = redondo(iva); campo('neto').value = redondo(sub - desc + numero(campo('iva-utilidad').value) + iva - numero(campo('retefuente').value));
  };

  form.addEventListener('input', e => {
    const el = e.target; cambios = true;
    if (el.dataset.origen) {
      const fila = listas[el.dataset.origen].find(f => f.nombre === el.value);
      if (fila && el.dataset.rellena) rellenar(fila, el.dataset.rellena);
      if ('titular' in el.dataset) { const id = form.querySelector('[data-empleado]'); if (id) id.value = fila?.id ?? ''; }
    }
    if ('equipoFila' in el.dataset) { const equipo = buscarEquipo(el.value); if (equipo) escribir(el.closest('[data-fila]'), filaDe(el.dataset.tabla, equipo)); }
    if (el.dataset.tabla === 'items' && el.dataset.col === '0' && el.value) { const iva = celdas(el.closest('[data-fila]'))[4]; if (!iva.value && !iva.dataset.visto) { iva.value = '19'; iva.dataset.visto = '1'; } }
    calcular();
  });
  document.getElementById('hojaEquipo')?.addEventListener('input', e => { const equipo = buscarEquipo(e.target.value); if (equipo) { rellenar(equipo, e.target.dataset.rellena); cambios = true; } });
  form.addEventListener('click', e => {
    const mas = e.target.closest('[data-agregar-fila]'), menos = e.target.closest('[data-quitar-fila]'), marca = e.target.closest('input[data-quitable]');
    if (mas) agregar(mas.dataset.agregarFila).querySelector('[data-tabla]').focus();
    if (menos) { const tr = menos.closest('[data-fila]'), k = tr.dataset.fila; if (filas(k).length > 1) tr.remove(); else celdas(tr).forEach(c => { c.value = ''; }); numerar(k); calcular(); cambios = true; }
    const equis = e.target.closest('[data-equis]'); if (equis) { equis.value = equis.value ? '' : 'X'; cambios = true; }
    if (marca) { if (marca.dataset.puesta) { marca.checked = false; delete marca.dataset.puesta; } else { form.querySelectorAll(`input[name="${marca.name}"]`).forEach(m => delete m.dataset.puesta); marca.dataset.puesta = '1'; } }
  });
  form.querySelectorAll('input[data-quitable]:checked').forEach(m => { m.dataset.puesta = '1'; });
  form.addEventListener('keydown', e => { if ('equis' in (e.target.dataset || {}) && (e.key === ' ' || e.key.toLowerCase() === 'x')) { e.preventDefault(); e.target.click(); } });
  // Al pegar celdas copiadas de Excel se llenan las filas que hagan falta.
  form.addEventListener('paste', e => {
    const celda = e.target.closest?.('[data-tabla]'); if (!celda) return; const t = e.clipboardData.getData('text'); if (!/[\t\n]/.test(t.trim())) return; e.preventDefault();
    const k = celda.dataset.tabla; let tr = celda.closest('[data-fila]'); const desde = Number(celda.dataset.col);
    t.replace(/\r/g, '').replace(/\n$/, '').split('\n').forEach((l, n) => { if (n) tr = filas(k)[filas(k).indexOf(tr) + 1] || agregar(k); const v = []; l.split('\t').forEach((x, i) => { v[desde + i] = x.trim(); }); escribir(tr, v); }); cambios = true; calcular();
  });

  // La hoja se ajusta al ancho disponible; las cuadrículas de veinte columnas conservan su tamaño y se desplazan.
  const papel = document.querySelector('.hf-papel');
  const ajustar = () => { const escala = Number(papel.dataset.escala); papel.style.zoom = 1; const cabe = (papel.parentElement.clientWidth - 50) / papel.offsetWidth; papel.style.zoom = cabe < .55 ? escala : Math.min(escala, cabe); };
  if (papel) new ResizeObserver(ajustar).observe(papel.parentElement);

  document.getElementById('hojaCargar')?.addEventListener('click', e => {
    const k = e.currentTarget.dataset.filas, area = document.getElementById('hojaArea').value, aviso = document.getElementById('hojaAviso'), elegidos = datos.equipos.filter(x => !area || x.area === area); let n = 0;
    if (k === 'direcciones') filas(k).forEach(tr => { const c = celdas(tr), equipo = c[0].value.trim() && elegidos.find(x => x.ip === c[0].value.trim()); if (equipo) { escribir(tr, filaRed(equipo)); n++; } });
    else {
      const mapa = columnasEquipo(k), dato = !mapa || mapa.includes('codigo') ? 'codigo' : 'serie', col = mapa ? mapa.indexOf(dato) : 11, ya = new Set(filas(k).map(tr => celdas(tr)[col].value.trim()).filter(Boolean)), libres = filas(k).filter(vacia); let total = filas(k).length - libres.length;
      for (const equipo of elegidos) { if (equipo[dato] && ya.has(equipo[dato])) continue; if (total >= 300) break; escribir(libres.shift() || agregar(k), filaDe(k, equipo)); total++; n++; }
    }
    aviso.textContent = n ? `${n} equipos agregados.` : 'No hay equipos nuevos para agregar.'; if (n) cambios = true;
  });
  campo('segmento')?.addEventListener('change', e => { const red = /^(\d{1,3}\.\d{1,3}\.\d{1,3})\./.exec(e.target.value.trim())?.[1]; if (red) filas('direcciones').forEach(tr => { const c = celdas(tr)[0]; c.value = c.value.replace(/^\d{1,3}\.\d{1,3}\.\d{1,3}\./, red + '.'); }); });
  document.querySelector('[data-plantilla]')?.addEventListener('change', e => { location.href = `${e.target.dataset.plantilla}&plantilla=${encodeURIComponent(e.target.value)}`; });
  document.querySelectorAll('[data-frase]').forEach(s => s.addEventListener('change', () => { const t = campo(s.dataset.frase); if (s.value) poner(t, (t.value.trim() ? t.value.trim() + ' ' : '') + s.value); s.value = ''; }));

  // Agregar una opción a la lista sin salir del formato.
  const dialogo = document.getElementById('hojaOpcion'); let selector, anterior = '';
  form.addEventListener('focusin', e => { if (e.target.dataset?.agregarLista) anterior = e.target.value; });
  form.addEventListener('change', e => {
    if (e.target.dataset?.agregarLista && e.target.value === '__agregar__') { selector = e.target; selector.value = anterior; dialogo.querySelector('h2').textContent = 'Agregar opción: ' + selector.getAttribute('aria-label'); dialogo.querySelector('input').value = ''; dialogo.querySelector('[role=alert]').textContent = ''; dialogo.showModal(); }
    else if (e.target.dataset?.agregarLista) anterior = e.target.value;
  });
  dialogo?.querySelector('[data-cerrar]').addEventListener('click', () => dialogo.close());
  dialogo?.querySelector('form').addEventListener('submit', async e => {
    e.preventDefault(); const boton = e.submitter; if (boton) boton.disabled = true;
    try {
      const cuerpo = new URLSearchParams({ lista: selector.dataset.agregarLista, valor: dialogo.querySelector('input').value, __RequestVerificationToken: form.elements.__RequestVerificationToken.value });
      const r = await fetch(dialogo.dataset.url, { method: 'POST', body: cuerpo, headers: { 'X-Requested-With': 'XMLHttpRequest' } }), j = r.headers.get('Content-Type')?.includes('json') ? await r.json() : null;
      if (!r.ok || !j?.valor) throw new Error(j?.error || 'No se pudo agregar la opción. Inténtalo de nuevo.');
      form.querySelectorAll(`select[data-agregar-lista="${selector.dataset.agregarLista}"]`).forEach(s => { if (![...s.options].some(o => o.value === j.valor)) s.add(new Option(j.valor, j.valor), s.options[s.options.length - 1]); });
      dialogo.close(); poner(selector, j.valor); selector.focus();
    } catch (x) { dialogo.querySelector('[role=alert]').textContent = x.message; } finally { if (boton) boton.disabled = false; }
  });

  form.addEventListener('submit', e => {
    for (const a of form.querySelectorAll('[data-cuadricula]')) {
      guardar(a.dataset.cuadricula); const primera = form.querySelector(`[data-tabla="${a.dataset.cuadricula}"]`);
      if ('obligatoria' in a.dataset && !a.value) { e.preventDefault(); primera.setCustomValidity('Registra al menos una fila.'); primera.reportValidity(); primera.addEventListener('input', () => primera.setCustomValidity(''), { once: true }); return; }
    }
    cambios = false;
  });
  document.addEventListener('keydown', e => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') { e.preventDefault(); if (!dialogo?.open) form.requestSubmit(form.querySelector('[data-guardar]')); } });
  addEventListener('beforeunload', e => { if (cambios) e.preventDefault(); });
  calcular(); cambios = false;
})();
