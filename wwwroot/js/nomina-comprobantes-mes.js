// Listado mensual de comprobantes: selección, envío al correo uno por uno y descarga del XML.
// Usa delegación porque los filtros reemplazan el contenido sin recargar la página.
(() => {
    if (window.sigavComprobantesMes) return;
    window.sigavComprobantesMes = true;
    let cola = [], enviando = false, cancelar = false;
    const panel = () => document.querySelector('[data-cp-mes]');
    const ventana = () => document.getElementById('cp-confirmar');
    const token = () => panel().querySelector('[name=__RequestVerificationToken]').value;
    const casillas = () => [...panel().querySelectorAll('[data-cp-elegir]')];
    const marcadas = () => casillas().filter(c => c.checked);
    // El correo solo sale para quien tiene correo y nómina aprobada; imprimir y XML aceptan a cualquiera.
    const enviables = () => marcadas().filter(c => c.dataset.enviable === 'true');

    function contar() {
        const p = panel(); if (!p) return;
        const todas = casillas(), n = marcadas().length, maestra = p.querySelector('[data-cp-todos]'), boton = p.querySelector('[data-cp-enviar-varios]');
        if (boton) {
            const m = enviables().length; boton.disabled = m === 0;
            boton.querySelector('[data-cp-enviar-texto]').textContent = m ? `Enviar seleccionados (${m})` : 'Enviar seleccionados';
        }
        const imprimir = p.querySelector('[data-cp-imprimir-mes]'), xml = p.querySelector('[data-cp-xml-texto]');
        if (imprimir) {
            imprimir.dataset.base ??= imprimir.getAttribute('href');
            const hojas = marcadas().map(c => c.dataset.hoja).filter(Boolean);
            imprimir.href = hojas.length ? imprimir.dataset.base + '&seleccion=' + hojas.join(',') : imprimir.dataset.base;
            imprimir.querySelector('span').textContent = n ? `Imprimir seleccionados (${hojas.length})` : 'Imprimir todos';
            imprimir.classList.toggle('disabled', n > 0 && !hojas.length);
        }
        if (xml) xml.textContent = n ? `XML seleccionados (${n})` : 'XML del mes';
        if (maestra) { maestra.checked = n > 0 && n === todas.length; maestra.indeterminate = n > 0 && n < todas.length; }
    }
    function avisar(texto, error) {
        const r = panel().querySelector('[data-cp-resultado]');
        r.textContent = texto; r.hidden = false; r.classList.toggle('es-error', !!error);
        r.scrollIntoView({ block: 'nearest' });
    }
    function confirmar(filas) {
        cola = filas; panel().querySelector('[data-cp-resultado]').hidden = true;
        const v = ventana(), uno = filas.length === 1 ? filas[0].dataset : null, repetidos = filas.filter(f => /^\s*Enviado/.test(f.querySelector('[data-cp-envio]').textContent)).length;
        v.querySelector('#cp-confirmar-titulo').textContent = uno ? 'Enviar comprobante' : 'Enviar comprobantes';
        v.querySelector('[data-cp-pregunta]').textContent = (uno ? `Se enviará el comprobante de ${uno.nombre} a ${uno.correo}.` : `Se enviarán ${filas.length} comprobantes, cada uno al correo de su colaborador. No cierres esta página hasta que termine.`)
            + (repetidos ? (uno ? ' Ya se le había enviado antes.' : ` A ${repetidos} ya se les había enviado antes.`) : '');
        v.querySelector('[data-cp-avance]').hidden = true; v.querySelector('.progress-bar').style.width = '0';
        v.querySelector('[data-cp-fallos]').hidden = true; v.querySelector('[data-cp-fallos]').replaceChildren();
        v.querySelector('[data-cp-confirmar]').hidden = false;
        v.querySelector('[data-cp-cerrar]').textContent = 'Cancelar'; v.querySelector('[data-cp-cerrar]').disabled = false;
        bootstrap.Modal.getOrCreateInstance(v).show();
    }
    async function enviarUno(fila) {
        const p = panel(), datos = new URLSearchParams({ empresaId: p.dataset.empresa, mes: p.dataset.mes, contratoId: fila.dataset.cpFila, solicitud: crypto.randomUUID?.() ?? identificador() });
        const r = await fetch(p.dataset.enviar, { method: 'POST', credentials: 'same-origin', headers: { Accept: 'application/json', RequestVerificationToken: token() }, body: datos });
        if (!r.ok || r.redirected) {
            const json = (r.headers.get('content-type') ?? '').includes('json') ? await r.json() : null;
            throw new Error(json?.mensaje ?? 'No se pudo enviar. Comprueba tu sesión y tus permisos.');
        }
    }
    // Sin HTTPS el navegador no ofrece randomUUID.
    function identificador() {
        const b = crypto.getRandomValues(new Uint8Array(16)); b[6] = b[6] & 15 | 64; b[8] = b[8] & 63 | 128;
        return [...b].map((x, i) => ([4, 6, 8, 10].includes(i) ? '-' : '') + x.toString(16).padStart(2, '0')).join('');
    }
    async function enviarCola() {
        if (enviando) return;
        enviando = true; cancelar = false;
        const v = ventana(), avance = v.querySelector('[data-cp-avance]'), barra = avance.querySelector('.progress-bar'), pista = avance.querySelector('.progress'), texto = v.querySelector('[data-cp-avance-texto]'), fallos = v.querySelector('[data-cp-fallos]'), cerrar = v.querySelector('[data-cp-cerrar]');
        v.querySelector('[data-cp-confirmar]').hidden = true; v.querySelector('.btn-close').hidden = true; avance.hidden = false;
        cerrar.textContent = 'Detener'; cerrar.removeAttribute('data-bs-dismiss');
        let bien = 0, mal = 0;
        for (const [i, fila] of cola.entries()) {
            if (cancelar) break;
            texto.textContent = `Enviando ${i + 1} de ${cola.length}: ${fila.dataset.nombre}`;
            const estado = fila.querySelector('[data-cp-envio]');
            try { await enviarUno(fila); bien++; estado.textContent = 'Enviado al correo ahora'; const c = fila.querySelector('[data-cp-elegir]'); if (c) c.checked = false; }
            catch (error) {
                mal++; estado.textContent = 'No se confirmó el envío';
                const li = document.createElement('li'); li.textContent = `${fila.dataset.nombre}: ${error.message}`; fallos.append(li); fallos.hidden = false;
            }
            const parte = Math.round((i + 1) * 100 / cola.length); barra.style.width = parte + '%'; pista.setAttribute('aria-valuenow', parte);
        }
        const faltan = cola.length - bien - mal;
        texto.textContent = [bien === 1 ? '1 comprobante enviado' : `${bien} comprobantes enviados`, mal ? `${mal} con novedad` : '', faltan ? `${faltan} sin enviar` : ''].filter(Boolean).join(' · ') + '.';
        cerrar.textContent = 'Cerrar'; cerrar.disabled = false; cerrar.setAttribute('data-bs-dismiss', 'modal'); v.querySelector('.btn-close').hidden = false;
        enviando = false; contar();
    }
    document.addEventListener('change', e => {
        if (e.target.matches('[data-cp-todos]')) casillas().forEach(c => { c.checked = e.target.checked; });
        if (e.target.matches('[data-cp-todos],[data-cp-elegir]')) contar();
    });
    document.addEventListener('click', e => {
        const uno = e.target.closest('[data-cp-enviar]');
        if (uno) { if (uno.getAttribute('aria-disabled') === 'true') avisar(`${uno.closest('tr').dataset.nombre}: ${uno.dataset.consejo.toLowerCase()}.`, true); else confirmar([uno.closest('tr')]); }
        if (e.target.closest('[data-cp-enviar-varios]')) confirmar(enviables().map(c => c.closest('tr')));
        if (e.target.closest('[data-cp-confirmar]')) enviarCola();
        const cerrar = e.target.closest('[data-cp-cerrar]');
        if (cerrar && enviando) { cancelar = true; cerrar.disabled = true; cerrar.textContent = 'Deteniendo…'; }
    });
    document.addEventListener('submit', async e => {
        const form = e.target;
        if (!form.matches('[data-cp-xml]')) return;
        e.preventDefault();
        const boton = e.submitter ?? form.querySelector('button'), datos = new URLSearchParams(new FormData(form));
        if (boton.name) datos.set(boton.name, boton.value);
        else marcadas().forEach(c => datos.append('contratos', c.closest('tr').dataset.cpFila));
        boton.disabled = true;
        try {
            const r = await fetch(form.action, { method: 'POST', credentials: 'same-origin', headers: { Accept: 'application/json, */*' }, body: datos });
            const tipo = r.headers.get('content-type') ?? '';
            if (!r.ok || r.redirected || tipo.includes('html')) throw new Error(tipo.includes('json') ? (await r.json()).mensaje : 'No se pudo generar el XML. Comprueba tu sesión y tus permisos.');
            const nombre = /filename="?([^";]+)"?/.exec(r.headers.get('content-disposition') ?? '')?.[1] ?? 'nomina-electronica.xml';
            const enlace = document.createElement('a'); enlace.href = URL.createObjectURL(await r.blob()); enlace.download = nombre; enlace.dataset.download = ''; document.body.append(enlace); enlace.click(); enlace.remove(); setTimeout(() => URL.revokeObjectURL(enlace.href), 10000);
            const documento = r.headers.get('X-Documento'), fila = form.closest('tr');
            if (documento && fila) { fila.querySelector('[data-cp-documento]').textContent = documento; fila.querySelector('[data-cp-documento-estado]').textContent = r.headers.has('X-Firmado') ? 'Firmado' : 'Preparado'; }
            else setTimeout(() => location.reload(), 800);
        } catch (error) { avisar(error.message, true); }
        finally { boton.disabled = false; }
    }, true);
    // Al volver atrás el navegador puede restaurar las marcas.
    window.addEventListener('pageshow', contar);
    window.addEventListener('beforeunload', e => { if (enviando) e.preventDefault(); });
    contar();
})();
