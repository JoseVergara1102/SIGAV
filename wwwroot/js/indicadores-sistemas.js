(() => {
  const co = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
  const leer = v => { v = (v || '').trim().replace(',', '.'); return v === '' ? null : Number(v); };

  // Detalle de cada barra, igual con el puntero y con el teclado. Los mismos datos están en la tabla.
  const globo = document.createElement('div'); globo.className = 'ti-globo'; globo.hidden = true; globo.setAttribute('aria-hidden', 'true'); document.body.append(globo);
  document.querySelectorAll('.ti-barra').forEach(b => {
    const ver = () => {
      const fuerte = document.createElement('strong'), mes = document.createElement('span'), det = document.createElement('small');
      fuerte.textContent = b.dataset.valor; mes.textContent = b.dataset.mes; det.textContent = b.dataset.detalle;
      globo.replaceChildren(fuerte, mes, det); globo.hidden = false;
      const c = b.getBoundingClientRect(), g = globo.getBoundingClientRect();
      globo.style.left = Math.max(8, Math.min(innerWidth - g.width - 8, c.left + c.width / 2 - g.width / 2)) + 'px';
      globo.style.top = Math.max(8, c.top - g.height - 6) + 'px';
    };
    b.addEventListener('pointerenter', ver); b.addEventListener('focus', ver);
    b.addEventListener('pointerleave', () => globo.hidden = true); b.addEventListener('blur', () => globo.hidden = true);
  });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') globo.hidden = true; });
  addEventListener('scroll', () => globo.hidden = true, { passive: true });

  // En pantallas angostas, el mes y la pestaña actuales quedan a la vista.
  document.querySelectorAll('.ti-meses [aria-current], .ti-pestanas [aria-current]').forEach(a => { const c = a.parentElement; c.scrollLeft += a.getBoundingClientRect().left - c.getBoundingClientRect().left - (c.clientWidth - a.offsetWidth) / 2; });

  document.querySelector('[data-ti-filtros]')?.addEventListener('change', e => e.currentTarget.requestSubmit());

  // Detalle del indicador: el mes se elige en la lista, en la tabla o tocando su barra.
  const lista = document.querySelector('[data-ti-mes-leido]');
  if (lista) {
    const leerMes = m => {
      lista.value = m; document.querySelectorAll('[data-ti-panel]').forEach(p => p.hidden = p.dataset.tiPanel !== String(m));
      document.querySelectorAll('.ti-mes').forEach((t, k) => t.classList.toggle('ti-actual', k + 1 === Number(m)));
    };
    lista.addEventListener('change', () => leerMes(lista.value));
    document.querySelectorAll('[data-ti-leer]').forEach(a => a.addEventListener('click', () => leerMes(a.dataset.tiLeer)));
    document.querySelectorAll('.ti-barra').forEach(b => { b.addEventListener('click', () => leerMes(b.dataset.numero)); b.addEventListener('keydown', e => { if (e.key === 'Enter') leerMes(b.dataset.numero); }); });
  }

  // Vista previa del resultado; el cálculo que vale lo hace la base al guardar.
  document.querySelectorAll('[data-ti-indicador]').forEach(s => {
    const salida = s.querySelector('[data-ti-salida]'), inicial = salida.textContent, meta = Number(s.dataset.meta), factor = Number(s.dataset.factor), sufijo = s.dataset.sufijo, items = [...s.querySelectorAll('[data-ti-item]')], menor = s.dataset.menor === '1';
    const suma = d => { const v = [...s.querySelectorAll(`[data-ti="${d}"]`)].map(x => leer(x.value)); return v.every(x => x === null) ? null : v.reduce((a, x) => a + (x || 0), 0); };
    // Cada grupo de la lista de verificación vale lo mismo.
    const lista = () => { const g = {}; items.forEach(x => { const y = g[x.dataset.tiItem] ??= [0, 0]; y[1] += Number(x.dataset.peso); if (x.checked) y[0] += Number(x.dataset.peso); }); const v = Object.values(g); return [v.reduce((a, y) => a + y[0] / y[1], 0), v.length]; };
    const calcular = () => {
      if (items.length && !items.some(x => x.checked)) { salida.className = 'ti-salida'; salida.textContent = inicial; return; }
      const eq = s.querySelector('[data-ti="Programados"]'), [num, den] = items.length ? lista() : [suma(eq ? 'Realizados' : 'num'), suma(eq ? 'Programados' : 'den')];
      salida.className = 'ti-salida'; if (den === null || num === null && !eq || Number.isNaN(num) || Number.isNaN(den)) { salida.textContent = inicial; return; }
      if (den === 0) { salida.textContent = num > 0 ? 'El total no puede ser cero' : 'Sin casos en el mes'; return; }
      const r = Math.round((num || 0) * factor / den * 100) / 100, ok = menor ? r <= meta : r >= meta;
      salida.classList.add(ok ? 'ti-ok' : 'ti-mal'); salida.textContent = `${ok ? '✓' : '✕'} ${co.format(r)}${sufijo} · ${ok ? 'Cumple' : 'No cumple'}`;
    };
    s.addEventListener('input', calcular); calcular();
    s.querySelector('[data-ti-usar]')?.addEventListener('click', () => { s.querySelectorAll('[data-ti]').forEach(x => x.value = x.dataset.sugerido || '0'); s.dispatchEvent(new Event('input')); });
  });

  if (document.body.hasAttribute('data-ti-presentacion')) {
    const hojas = [...document.querySelectorAll('[data-ti-hoja]')], pos = document.querySelector('[data-ti-posicion]'); let n = 0;
    const ir = k => { n = Math.max(0, Math.min(hojas.length - 1, k)); hojas.forEach((h, i) => h.hidden = i !== n); pos.textContent = `${n + 1} de ${hojas.length}`; globo.hidden = true; document.querySelector('[data-ti-ir="-1"]').disabled = n === 0; document.querySelector('[data-ti-ir="1"]').disabled = n === hojas.length - 1; };
    document.querySelectorAll('[data-ti-ir]').forEach(b => b.addEventListener('click', () => ir(n + Number(b.dataset.tiIr))));
    document.querySelector('[data-ti-completa]').addEventListener('click', () => document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen().catch(() => {}));
    document.addEventListener('keydown', e => { if (['ArrowRight', 'PageDown'].includes(e.key)) ir(n + 1); else if (['ArrowLeft', 'PageUp'].includes(e.key)) ir(n - 1); else if (e.key === 'Home') ir(0); else if (e.key === 'End') ir(hojas.length - 1); });
    ir(0);
  }
})();
