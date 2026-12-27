(() => {
    'use strict';
    const nombreToken = /\{\s*nombre\s*\}/gi;
    const personalizar = (texto, nombre, saludo = false) => {
        const contiene = /\{\s*nombre\s*\}/i.test(texto);
        const resultado = texto.replace(nombreToken, () => nombre);
        return saludo && !contiene ? `Hola, ${nombre}.\n\n${resultado}` : resultado;
    };
    const conPeriodo = (asunto, cuerpo, periodo) => {
        periodo = periodo.trim();
        const anterior = /^Período: ([^\r\n]{1,80})\r?\n\r?\n/.exec(cuerpo);
        if (anterior) {
            cuerpo = cuerpo.slice(anterior[0].length);
            const sufijo = ' · ' + anterior[1];
            if (asunto.endsWith(sufijo)) asunto = asunto.slice(0, -sufijo.length);
        }
        if (periodo) {
            const patron = /\[(?:per[ií]odo)\]|\{\s*per[ií]odo\s*\}/gi;
            asunto = asunto.replace(patron, () => periodo);
            cuerpo = cuerpo.replace(patron, () => periodo);
            if (!asunto.endsWith(' · ' + periodo)) asunto += ' · ' + periodo;
            cuerpo = `Período: ${periodo}\n\n${cuerpo}`;
        }
        return { asunto: asunto.trim(), cuerpo: cuerpo.trim() };
    };
    const detalle = document.querySelector('[data-communication-detail]');
    if (detalle) {
        const contenido = JSON.parse(detalle.querySelector('[data-detail-content]').textContent);
        const selector = detalle.querySelector('[data-preview-recipient]');
        const actualizar = () => {
            const opcion = selector.selectedOptions[0];
            if (!opcion) return;
            detalle.querySelector('[data-detail-address]').textContent = opcion.dataset.correo;
            detalle.querySelector('[data-detail-subject]').textContent = personalizar(contenido.Asunto, opcion.dataset.nombre);
            detalle.querySelector('[data-detail-body]').textContent = personalizar(contenido.Cuerpo, opcion.dataset.nombre, true);
        };
        selector.addEventListener('change', actualizar); actualizar();
    }
    const form = document.querySelector('[data-communication-editor]');
    if (!form) return;
    const tipo = form.querySelector('[name="Tipo"]');
    const grupo = form.querySelector('[name="Grupo"][type="checkbox"]');
    const dependencia = form.querySelector('[name="DependenciaId"]');
    const adjunto = form.querySelector('[name="Adjunto"]');
    const asunto = form.querySelector('[name="Asunto"]');
    const cuerpo = form.querySelector('[name="Cuerpo"]');
    const periodo = form.querySelector('[name="Periodo"]');
    const preview = form.querySelector('[data-editor-preview]');
    const plantillas = JSON.parse(document.getElementById('plantillas-comunicacion')?.textContent || '[]');
    let destinatario, request, revision = 0;
    function render() {
        const contenido = conPeriodo(asunto.value, cuerpo.value, periodo.value);
        const nombre = destinatario?.nombre;
        const saludo = form.querySelector('[data-composer-greeting]');
        if (saludo) saludo.textContent = nombre ? `Saludo automático: Hola, ${nombre}.` : 'El saludo se carga al seleccionar al colaborador.';
        preview.querySelector('[data-preview-address]').textContent = nombre ? `${nombre} · ${destinatario.correo || 'Sin correo válido'}` : 'Sin destinatario seleccionado';
        preview.querySelector('[data-preview-subject]').textContent = nombre ? personalizar(contenido.asunto, nombre) : contenido.asunto;
        const texto = nombre ? personalizar(contenido.cuerpo, nombre, true) : contenido.cuerpo;
        preview.querySelector('[data-preview-body]').textContent = texto;
        const errores = [];
        if (/[\r\n{}\[\]]/.test(periodo.value) || periodo.value.trim().length > 80) errores.push('Revisa el período: admite hasta 80 caracteres sin marcadores.');
        if (/\[[^\]\r\n]{1,100}\]|\{[^{}\r\n]{1,100}\}/.test(contenido.asunto + '\n' + texto)) errores.push('Hay campos pendientes de completar en el mensaje.');
        if ((nombre ? personalizar(contenido.asunto, nombre) : contenido.asunto).length > 200 || contenido.cuerpo.length > 12000) errores.push('El contenido con el período supera el límite permitido.');
        preview.querySelector('[data-preview-state]').textContent = [destinatario?.mensaje || 'Selecciona un destinatario para cargar su nombre y correo.', ...errores].join(' ');
    }
    async function cargarDestinatario() {
        request?.abort(); const actual = ++revision;
        const empleado = form.querySelector('[name="EmpleadoId"]')?.value || form.dataset.previewEmpleado || '';
        const esGrupo = grupo?.checked || false;
        if (!esGrupo && !empleado) { destinatario = null; render(); return; }
        request = new AbortController(); destinatario = { mensaje: 'Cargando nombre y correo desde la ficha…' }; render();
        const url = new URL(form.dataset.previewUrl, location.origin);
        url.search = new URLSearchParams({ empleadoId: empleado, grupo: String(esGrupo), dependenciaId: dependencia?.value || '' });
        try {
            const respuesta = await fetch(url, { signal: request.signal, cache: 'no-store' });
            if (!respuesta.ok) throw new Error();
            const datos = await respuesta.json();
            if (actual !== revision) return;
            destinatario = datos; render();
        } catch (error) {
            if (actual !== revision || error.name === 'AbortError') return;
            destinatario = { mensaje: 'No fue posible cargar la vista previa. Vuelve a seleccionar al colaborador para reintentar.' }; render();
        }
    }
    function actualizarOpciones() {
        const plantilla = plantillas.find(p => p.Codigo === tipo?.value);
        if (!plantilla || !grupo) return;
        if (plantilla.Individual) grupo.checked = false;
        grupo.disabled = plantilla.Individual;
        document.getElementById('opcion-grupo').hidden = plantilla.Individual;
        document.getElementById('destino-individual').hidden = grupo.checked;
        document.getElementById('destino-grupo').hidden = !grupo.checked;
        adjunto.disabled = grupo.checked;
        if (grupo.checked) adjunto.value = '';
    }
    document.getElementById('cargar-plantilla')?.addEventListener('click', () => {
        if (!window.confirm('¿Sustituir el asunto y el mensaje? Se conservarán el destinatario y el período.')) return;
        const plantilla = plantillas.find(p => p.Codigo === tipo.value);
        if (!plantilla) return;
        asunto.value = plantilla.Asunto; cuerpo.value = plantilla.Cuerpo; render();
    });
    [asunto, cuerpo, periodo].forEach(campo => campo.addEventListener('input', render));
    form.addEventListener('change', event => {
        if (['EmpleadoId', 'Grupo', 'DependenciaId', 'Tipo'].includes(event.target.name)) { actualizarOpciones(); cargarDestinatario(); }
    });
    actualizarOpciones(); cargarDestinatario(); render();
})();
