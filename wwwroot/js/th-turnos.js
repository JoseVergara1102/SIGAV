// Cuadro de turnos. Usa delegación: la búsqueda en vivo puede reemplazar el contenido de la página.
(() => {
    'use strict';
    const $ = (s, base = document) => base.querySelector(s), $$ = (s, base = document) => [...base.querySelectorAll(s)];
    let herramienta = '', trazo = null, otros = false, guardando = Promise.resolve(), ciclo = [];
    const cuadro = () => $('[data-tq]');
    const color = () => getComputedStyle($('[data-tool].active') || document.body).getPropertyValue('--c') || '#888';
    function estado(texto, tipo = '') { const e = $('[data-tq-estado]'); if (e) { e.textContent = texto; e.className = 'tq-hint' + (tipo ? ' is-' + tipo : ''); } }
    const personas = todos => { const filas = $$('[data-emp]', cuadro()); const elegidas = filas.filter(f => $('[data-tq-persona]', f)?.checked); return (elegidas.length || !todos ? elegidas : filas).map(f => Number(f.dataset.emp)); };

    function verOtros() { document.body.classList.toggle('tq-ver-otros', otros); const b = $('[data-tq-otros]'); if (b) { b.setAttribute('aria-expanded', otros); b.textContent = otros ? 'Ocultar turnos de otros grupos' : 'Ver turnos de otros grupos'; } }
    function elegirHerramienta() {
        const botones = $$('[data-tool]');
        const activo = botones.find(b => b.dataset.tool === herramienta);
        botones.forEach(b => { b.classList.toggle('active', b === activo); b.setAttribute('aria-pressed', b === activo); });
        const selector = $('[data-tq-selector]');
        if (!selector) return;
        const turno = activo?.dataset.nombre;
        selector.classList.toggle('active', Boolean(turno));
        const etiqueta = $('[data-tq-turno]', selector);
        if (!turno) { etiqueta.textContent = 'Asignar turno'; return; }
        const codigo = document.createElement('b'), nombre = document.createElement('span');
        codigo.className = 'tq-current-code'; codigo.textContent = activo.dataset.codigo;
        codigo.style.setProperty('--c', color()); nombre.textContent = turno;
        etiqueta.replaceChildren(codigo, nombre);
    }

    function cerrarMenu(boton) {
        const control = boton.closest('.dropdown-menu.show')?.parentElement.querySelector('[data-bs-toggle="dropdown"]');
        if (!control) return;
        bootstrap.Dropdown.getInstance(control)?.hide();
        control.focus();
    }

    async function refrescar() {
        // Mientras se programa se conserva la misma lista: asignar el primer turno no esconde a los demás.
        const url = new URL(location.href), mostrar = cuadro().dataset.mostrar; if (mostrar) { url.searchParams.set('mostrar', mostrar); history.replaceState(history.state, '', url.href); }
        const respuesta = await fetch(url.href, { headers: { Accept: 'text/html' } });
        if (!respuesta.ok || respuesta.redirected) throw Error('No se pudo actualizar el cuadro. Recarga la página.');
        const nueva = new DOMParser().parseFromString(await respuesta.text(), 'text/html');
        const marcadas = new Set(personas(false));
        for (const actual of $$('[data-tq-refrescar]')) { const otra = $(`[data-tq-refrescar="${actual.dataset.tqRefrescar}"]`, nueva); if (otra) actual.replaceWith(document.adoptNode(otra)); }
        $$('[data-emp]', cuadro()).forEach(f => { const c = $('[data-tq-persona]', f); if (c) c.checked = marcadas.has(Number(f.dataset.emp)); });
        if (!$$('[data-tool]').some(b => b.dataset.tool === herramienta)) herramienta = '';
        elegirHerramienta(); verOtros();
        iniciarFoco();
    }
    async function enviar(ruta, datos) {
        const c = cuadro(); c.setAttribute('aria-busy', 'true'); estado('Guardando…');
        try {
            const respuesta = await fetch(ruta, { method: 'POST', headers: { 'Content-Type': 'application/json', Accept: 'application/json', RequestVerificationToken: $('[name=__RequestVerificationToken]', c).value }, body: JSON.stringify(datos) });
            if (respuesta.redirected || !(respuesta.headers.get('content-type') || '').includes('json')) throw Error('La sesión o los permisos cambiaron. Recarga la página para continuar.');
            const r = await respuesta.json(); if (!respuesta.ok) throw Error(r.mensaje || 'No se pudo guardar el cambio.');
            await refrescar();
            const partes = []; if (r.creados) partes.push(`${r.creados} turno${r.creados === 1 ? '' : 's'} asignado${r.creados === 1 ? '' : 's'}`); if (r.quitados) partes.push(`${r.quitados} retirado${r.quitados === 1 ? '' : 's'}`);
            const base = partes.length ? partes.join(' y ') + '.' : 'Sin cambios.';
            if (r.totalOmitidos) estado(`${base} No se asignaron ${r.totalOmitidos}: ${r.omitidos.slice(0, 4).join('; ')}${r.totalOmitidos > 4 ? '…' : '.'}`, 'warn'); else estado(base);
            return true;
        } catch (error) { $$('.is-painting').forEach(x => x.classList.remove('is-painting')); estado(error.message, 'error'); return error.message; }
        finally { cuadro()?.removeAttribute('aria-busy'); }
    }
    const encolar = (ruta, datos) => (guardando = guardando.then(() => enviar(ruta, datos)));

    // ---- Pintar ----
    function marcar(celda) { if (!celda || trazo.celdas.has(celda)) return; trazo.celdas.add(celda); celda.style.setProperty('--pinta', trazo.color); celda.classList.add('is-painting'); }
    function rectangulo(hasta) {
        // El arrastre cubre un bloque, aunque el puntero salte celdas.
        const filas = $$('[data-emp]', cuadro()), f1 = filas.indexOf(trazo.origen.parentElement), f2 = filas.indexOf(hasta.parentElement), c1 = trazo.origen.cellIndex, c2 = hasta.cellIndex;
        trazo.celdas.forEach(c => c.classList.remove('is-painting')); trazo.celdas.clear();
        for (let f = Math.min(f1, f2); f <= Math.max(f1, f2); f++) for (let c = Math.min(c1, c2); c <= Math.max(c1, c2); c++) marcar(filas[f].cells[c]);
    }
    function terminar() {
        if (!trazo) return; const t = trazo; trazo = null;
        const celdas = [...t.celdas].map(c => ({ empleadoId: Number(c.parentElement.dataset.emp), dia: c.dataset.dia }));
        if (celdas.length) encolar(cuadro().dataset.pintar, { tipoId: Number(t.tipo), celdas });
    }
    function asignar(celda) { trazo = { tipo: herramienta, color: color(), origen: celda, celdas: new Set() }; marcar(celda); terminar(); }
    document.addEventListener('pointerdown', e => {
        const celda = e.target.closest?.('td[data-dia]'); if (!celda || herramienta === '' || e.pointerType !== 'mouse' || e.button !== 0) return;
        e.preventDefault(); trazo = { tipo: herramienta, color: color(), origen: celda, celdas: new Set() }; marcar(celda);
    });
    document.addEventListener('pointerover', e => { if (!trazo) return; const celda = e.target.closest?.('td[data-dia]'); if (celda) rectangulo(celda); });
    document.addEventListener('pointerup', terminar);
    document.addEventListener('pointercancel', () => { trazo?.celdas.forEach(c => c.classList.remove('is-painting')); trazo = null; });

    // ---- Detalle ----
    const enlace = (texto, href) => { const a = document.createElement('a'); a.textContent = texto; a.href = href; return a; };
    function detalle(celda) {
        const d = $('[data-tq-detalle]'), c = cuadro().dataset, fila = celda.parentElement, emp = fila.dataset.emp, fecha = new Date(celda.dataset.dia + 'T12:00:00');
        $('[data-titulo]', d).textContent = `${$('.tq-name a', fila).textContent} · ${fecha.toLocaleDateString('es-CO', { weekday: 'long', day: 'numeric', month: 'long' })}`;
        const lista = $('[data-lista]', d); lista.replaceChildren();
        for (const chip of $$('.tq-chip,.tq-off', celda)) { const linea = document.createElement('div'), texto = document.createElement('span'); texto.textContent = chip.title; linea.append(texto); if (chip.dataset.id && c.editar) linea.append(enlace('Cambiar horario', `${c.editar}/${chip.dataset.id}`)); lista.append(linea); }
        if (!lista.children.length) lista.textContent = 'Día libre: no hay turno programado.';
        const agregar = $('[data-agregar]', d); agregar.hidden = !c.registrar; agregar.href = `${c.registrar}?empleadoId=${emp}&dia=${celda.dataset.dia}`; $('a[data-calendario]', d).href = `${c.calendario}/${emp}?fecha=${celda.dataset.dia}`; d.showModal();
    }

    // ---- Teclado: flechas para moverse, Enter para asignar o ver ----
    function iniciarFoco() { const primera = $('td[data-dia]', cuadro()); if (primera) primera.tabIndex = 0; }
    document.addEventListener('keydown', e => {
        const celda = e.target.closest?.('td[data-dia]'); if (!celda) return;
        if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); if (herramienta === '') detalle(celda); else asignar(celda); return; }
        const filas = $$('[data-emp]', cuadro()), f = filas.indexOf(celda.parentElement);
        const otra = { ArrowLeft: celda.previousElementSibling, ArrowRight: celda.nextElementSibling, ArrowUp: filas[f - 1]?.cells[celda.cellIndex], ArrowDown: filas[f + 1]?.cells[celda.cellIndex] }[e.key];
        if (otra?.dataset.dia) { e.preventDefault(); celda.tabIndex = -1; otra.tabIndex = 0; otra.focus(); }
    });

    // ---- Secuencia ----
    function pintarCiclo() {
        const c = $('[data-ciclo]'); c.replaceChildren(); if (!ciclo.length) { c.textContent = 'Ejemplo: Día, Noche, Libre, Libre. Se repite hasta la fecha final.'; return; }
        ciclo.forEach((p, i) => { const b = document.createElement('button'); b.type = 'button'; b.className = 'tq-chip'; b.style.setProperty('--c', p.color); b.textContent = p.codigo; b.title = 'Quitar este paso'; b.setAttribute('aria-label', `Quitar el paso ${i + 1}, ${p.codigo}`); b.onclick = () => { ciclo.splice(i, 1); pintarCiclo(); }; c.append(b); });
    }
    document.addEventListener('click', async e => {
        const t = e.target.closest?.('button,a,td[data-dia],input'); if (!t) return;
        if (t.matches('td[data-dia]')) { if (herramienta === '') detalle(t); else if (e.pointerType && e.pointerType !== 'mouse') asignar(t); }
        else if (t.matches('[data-tq-otros]')) { otros = !otros; if (!otros && $(`.tq-tool.is-other[data-tool="${herramienta}"]`)) { herramienta = ''; elegirHerramienta(); estado(''); } verOtros(); }
        else if (t.dataset.tool !== undefined) {
            herramienta = t.dataset.tool;
            elegirHerramienta();
            cerrarMenu(t);
            estado(herramienta === '' ? '' : herramienta === '0' ? 'Selecciona o arrastra sobre los días que quieras borrar.' : 'Selecciona o arrastra sobre los días para asignar el turno.');
        }
        else if (t.matches('[data-tq-configurar]')) { cerrarMenu(t); const d = $('[data-tq-config]'); editarTipo($(`[data-tipo="${herramienta || 0}"]`, d) || $('[data-tipo]', d)); d.showModal(); $('[data-tipo].active', d).scrollIntoView({ block: 'nearest', inline: 'nearest' }); formTipo().elements.Nombre.focus(); }
        else if (t.dataset.tipo !== undefined) editarTipo(t);
        else if (t.dataset.grupoTurno !== undefined) { editarGrupo(t); formGrupo().elements.nombre.focus(); }
        else if (t.matches('[data-grupo-eliminar]')) eliminar(t, formGrupo(), formGrupo().elements.id.value);
        else if (t.matches('[data-tipo-eliminar]')) eliminar(t, formTipo(), formTipo().elements.Id.value);
        else if (t.matches('[data-tq-todos]')) $$('[data-tq-persona]').forEach(c => { c.checked = t.checked; });
        else if (t.matches('[data-tq-marcar]')) $$('[name=empleados]').forEach(c => { c.checked = t.checked; });
        else if (t.matches('[data-tq-copiar]')) { cerrarMenu(t); encolar(cuadro().dataset.copiar, { empleados: personas(true), vista: cuadro().dataset.vista, fecha: cuadro().dataset.fecha }); }
        else if (t.matches('[data-tq-patron]')) {
            cerrarMenu(t);
            const d = $('[data-tq-secuencia]'), n = personas(false).length; if (!n) { estado('Marca primero, junto al nombre, a las personas que llevarán la secuencia.', 'warn'); return; }
            $('[data-personas]', d).textContent = `Se aplicará a ${n} persona${n === 1 ? '' : 's'}.`; $('[data-error]', d).textContent = ''; $('[data-desde]', d).value = cuadro().dataset.fecha; $('[data-hasta-fecha]', d).value = cuadro().dataset.hasta; pintarCiclo(); d.showModal();
        }
        else if (t.dataset.paso !== undefined) { if (ciclo.length < 42) ciclo.push({ id: Number(t.dataset.paso), codigo: t.dataset.codigo, color: t.dataset.color }); pintarCiclo(); }
        else if (t.matches('[data-aplicar]')) {
            const d = t.closest('dialog'); if (!$('[data-desde]', d).value || !$('[data-hasta-fecha]', d).value) { $('[data-error]', d).textContent = 'Indica las dos fechas.'; return; }
            t.disabled = true; const r = await encolar(cuadro().dataset.patron, { empleados: personas(false), ciclo: ciclo.map(p => p.id), desde: $('[data-desde]', d).value, hasta: $('[data-hasta-fecha]', d).value, escalonar: Number($('[data-escalonar]', d).value) || 0, reemplazar: $('[data-reemplazar]', d).checked });
            t.disabled = false; if (r === true) d.close(); else $('[data-error]', d).textContent = r;
        }
        else if (t.matches('[data-cerrar]')) t.closest('dialog').close();
        else if (t.dataset.horario !== undefined) {
            const f = t.closest('form'), dia = (f.elements.Inicio.value || new Date().toISOString()).slice(0, 10), fin = new Date(dia + 'T12:00:00Z'); if (t.dataset.cruza === '1') fin.setUTCDate(fin.getUTCDate() + 1);
            f.elements.Tipo.value = t.dataset.nombre; f.elements.TipoTurnoId.value = t.dataset.id; f.elements.Inicio.value = `${dia}T${t.dataset.inicio}`; f.elements.Fin.value = `${fin.toISOString().slice(0, 10)}T${t.dataset.fin}`; f.elements.DescansoMinutos.value = t.dataset.descanso;
        }
    });

    // ---- Configurar turnos ----
    const formTipo = () => $('[data-tq-tipo]'), formGrupo = () => $('[data-tq-grupo]');
    function avisoTipo(texto, tipo = '') { const e = $(formGrupo().hidden ? '[data-tipo-estado]' : '[data-grupo-estado]'); e.textContent = texto; e.className = 'is-wide tq-hint' + (tipo ? ' is-' + tipo : ''); }
    function horasTipo() {
        const f = formTipo().elements, m = v => { const [h, n] = v.split(':').map(Number); return h * 60 + n; }, salida = $('[data-tipo-horas]');
        if (!f.HoraInicio.value || !f.HoraFin.value) { salida.textContent = 'Indica la hora inicial y la final.'; return; }
        const cruza = m(f.HoraFin.value) <= m(f.HoraInicio.value), total = (m(f.HoraFin.value) - m(f.HoraInicio.value) + (cruza ? 1440 : 0) - (Number(f.DescansoMinutos.value) || 0)) / 60;
        salida.textContent = total <= 0 ? 'El descanso debe ser menor que la duración del turno.' : `${total.toLocaleString('es-CO', { maximumFractionDigits: 2 })} horas por turno${cruza ? '. Termina al día siguiente.' : '.'}`;
    }
    function elegirEnLista(boton, grupo) { formTipo().hidden = grupo; formGrupo().hidden = !grupo; $$('[data-tipo],[data-grupo-turno]').forEach(b => { b.classList.toggle('active', b === boton); b.setAttribute('aria-pressed', b === boton); }); boton.scrollIntoView({ block: 'nearest', inline: 'nearest' }); }
    function editarGrupo(boton) {
        const e = formGrupo().elements, d = boton.dataset, nuevo = d.grupoTurno === '0'; elegirEnLista(boton, true);
        $('[data-grupo-titulo]').textContent = nuevo ? 'Nuevo grupo' : d.nombre; e.id.value = d.grupoTurno; e.marca.value = d.marca || ''; e.nombre.value = d.nombre || '';
        $$('[name=servicios]', formGrupo()).forEach(c => { c.checked = !nuevo && c.dataset.de === d.grupoTurno; const ahora = $('[data-ahora]', c.parentElement); if (ahora) ahora.hidden = c.checked; });
        const borrar = $('[data-grupo-eliminar]'); if (borrar) borrar.hidden = nuevo || Number(d.total) > 0; $('[data-grupo-guardar]').textContent = nuevo ? 'Crear grupo' : 'Guardar'; avisoTipo('');
    }
    function editarTipo(boton) {
        const f = formTipo(), e = f.elements, d = boton.dataset, nuevo = d.tipo === '0', orden = Math.max(0, ...$$('[data-orden]', $('[data-tq-config]')).map(b => Number(b.dataset.orden)));
        elegirEnLista(boton, false);
        const libres = ['#0f766e', '#7a4fa3', '#2f7d32', '#b0456f', '#3f6ea8', '#8a5a2b'], usados = new Set($$('[data-color]', $('[data-tq-config]')).map(b => b.dataset.color));
        $('[data-tipo-titulo]').textContent = nuevo ? 'Nuevo turno' : d.nombre;
        e.GrupoId.value = d.grupo || ''; e.Id.value = d.tipo; e.marca.value = d.marca || ''; e.Orden.value = nuevo ? Math.min(999, orden + 10) : d.orden; e.Nombre.value = d.nombre || ''; e.Codigo.value = d.codigo || '';
        e.HoraInicio.value = d.inicio || ''; e.HoraFin.value = d.fin || ''; e.DescansoMinutos.value = d.descanso || 0; e.Color.value = d.color || libres.find(c => !usados.has(c)) || libres[0]; e.Activo.checked = nuevo || d.activo === '1';
        const borrar = $('[data-tipo-eliminar]'); if (borrar) borrar.hidden = nuevo; $('[data-tipo-guardar]').textContent = nuevo ? 'Crear turno' : 'Guardar';
        const n = Number(d.futuros) || 0, otros = Number(d.distintos) || 0; e.actualizar.checked = false; $('[data-tipo-programados]').hidden = !n;
        $('[data-tipo-programados-texto]').textContent = n === 1 ? 'Actualizar también el turno ya programado que no ha empezado' : `Actualizar también los ${n} turnos ya programados que no han empezado`;
        $('[data-tipo-programados-nota]').textContent = 'Incluye a todas las personas, no solo a las que ves en el cuadro.' + (otros ? ` ${otros === 1 ? '1 tiene hoy un horario distinto y también cambiará' : `${otros} tienen hoy un horario distinto y también cambiarán`}.` : '') + ' Si no la marcas, conservan su horario.';
        avisoTipo(''); horasTipo();
    }
    async function enviarTipo(ruta, datos, boton, codigo, grupo) {
        boton.disabled = true; avisoTipo('Guardando…');
        try {
            const respuesta = await fetch(ruta, { method: 'POST', headers: { Accept: 'application/json', RequestVerificationToken: $('[name=__RequestVerificationToken]', cuadro()).value }, body: datos });
            if (respuesta.redirected || !(respuesta.headers.get('content-type') || '').includes('json')) throw Error('La sesión o los permisos cambiaron. Recarga la página para continuar.');
            const r = await respuesta.json(); if (!respuesta.ok) throw Error(r.mensaje || 'No se pudo guardar el turno.');
            ciclo = []; await refrescar(); const lista = $('[data-tq-config]');
            const deGrupo = grupo && $$('[data-grupo-turno]', lista).find(b => b.dataset.nombre === grupo);
            if (deGrupo) editarGrupo(deGrupo); else editarTipo($$('[data-codigo]', lista).find(b => b.dataset.codigo === codigo) || $('[data-tipo]', lista)); avisoTipo(r.mensaje, 'ok');
        } catch (error) { avisoTipo(error.message, 'error'); }
        finally { boton.disabled = false; }
    }
    function eliminar(boton, f, id) {
        const datos = new URLSearchParams({ id, marca: f.elements.marca.value });
        if (boton.dataset.confirmar !== id) { boton.dataset.confirmar = id; boton.textContent = 'Confirmar eliminación'; setTimeout(() => { delete boton.dataset.confirmar; boton.textContent = 'Eliminar'; }, 4000); return; }
        delete boton.dataset.confirmar; boton.textContent = 'Eliminar'; enviarTipo(f.dataset.eliminar, datos, boton, '');
    }
    document.addEventListener('input', e => { if (e.target.closest?.('[data-tq-tipo]')) horasTipo(); });
    document.addEventListener('submit', e => {
        if (e.target.matches?.('[data-tq-grupo]')) { e.preventDefault(); e.stopImmediatePropagation(); const g = e.target; enviarTipo(g.action, new URLSearchParams(new FormData(g)), $('[data-grupo-guardar]'), '', g.elements.nombre.value.trim().replace(/ +/g, ' ')); return; }
        if (!e.target.matches?.('[data-tq-tipo]')) return; e.preventDefault(); e.stopImmediatePropagation();
        const f = e.target; enviarTipo(f.action, new URLSearchParams(new FormData(f)), $('[data-tipo-guardar]'), f.elements.Codigo.value.trim().toUpperCase());
    }, true);
    document.addEventListener('sigav:content-updated', e => {
        if (!e.detail?.search || !cuadro()) return;
        herramienta = ''; otros = false; trazo = null;
        elegirHerramienta(); verOtros(); iniciarFoco();
    });
    if (cuadro()) iniciarFoco();
})();
