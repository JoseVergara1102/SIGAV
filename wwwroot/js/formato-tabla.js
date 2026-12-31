// Convierte el texto de una cuadrícula (una fila por línea, celdas separadas con «|») en una tabla editable.
document.querySelectorAll('textarea[data-columnas]').forEach(area => {
  const columnas = area.dataset.columnas.split('|'), solo = area.disabled;
  const caja = document.createElement('div'); caja.className = 'table-responsive formato-cuadricula';
  const tabla = document.createElement('table'); tabla.className = 'table table-sm align-middle'; const cab = tabla.createTHead().insertRow(), cuerpo = tabla.createTBody();
  columnas.forEach(c => { const th = document.createElement('th'); th.textContent = c; cab.append(th); }); cab.append(document.createElement('th'));
  const guardar = () => { area.value = [...cuerpo.rows].map(f => [...f.querySelectorAll('input')].map(i => i.value.replaceAll('|', '/').trim())).filter(f => f.some(Boolean)).map(f => f.join(' | ')).join('\n'); };
  const fila = (valores = []) => {
    const tr = cuerpo.insertRow();
    columnas.forEach((c, i) => { const e = document.createElement('input'); e.className = 'form-control form-control-sm'; e.setAttribute('aria-label', c); if (c === 'Contraseña') { e.autocomplete = 'off'; e.spellcheck = false; e.maxLength = 100; } e.value = valores[i] || ''; tr.insertCell().append(e); });
    const q = document.createElement('button'); q.type = 'button'; q.className = 'btn btn-sm btn-outline-secondary'; q.textContent = 'Quitar'; q.addEventListener('click', () => { tr.remove(); if (!cuerpo.rows.length) fila(); guardar(); }); tr.insertCell().append(q); return tr;
  };
  const previas = area.value.split('\n').filter(l => l.trim()); previas.forEach(l => fila(l.split('|').map(x => x.trim()))); if (!previas.length) fila();
  // Al pegar varias celdas copiadas de Excel se llenan las filas que hagan falta.
  cuerpo.addEventListener('paste', e => {
    const texto = e.clipboardData.getData('text'); if (!/[\t\n]/.test(texto.trim())) return; e.preventDefault();
    const celda = e.target.closest('td'); let tr = celda.parentElement; const desde = celda.cellIndex;
    texto.replace(/\r/g, '').replace(/\n$/, '').split('\n').forEach((l, n) => { if (n) tr = tr.nextElementSibling || fila(); l.split('\t').forEach((v, i) => { const x = tr.cells[desde + i]?.querySelector('input'); if (x) x.value = v.trim(); }); }); guardar();
  });
  cuerpo.addEventListener('input', e => { if (e.target.getAttribute('aria-label') === 'Contraseña') e.target.setCustomValidity(e.target.value.includes('|') ? 'La contraseña no puede llevar el signo |.' : ''); guardar(); });
  const mas = document.createElement('button'); mas.type = 'button'; mas.className = 'btn btn-sm btn-outline-primary'; mas.textContent = 'Agregar fila'; mas.addEventListener('click', () => fila().querySelector('input').focus());
  caja.append(tabla); area.after(caja, mas); area.hidden = true;
  // Un campo oculto no puede mostrar el aviso del navegador; se avisa en la primera celda.
  if (area.required) { area.required = false; area.form.addEventListener('submit', e => { guardar(); const p = cuerpo.querySelector('input'); p.setCustomValidity(area.value ? '' : 'Registra al menos una fila.'); if (!area.value) { e.preventDefault(); p.reportValidity(); } }); cuerpo.addEventListener('input', () => cuerpo.querySelector('input').setCustomValidity('')); }
});
