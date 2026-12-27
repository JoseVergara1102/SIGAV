const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const source = fs.readFileSync('wwwroot/js/comunicaciones-th.js', 'utf8');
const element = (value = '') => ({ value, name: '', textContent: '', dataset: {}, checked: false, disabled: false, listeners: {}, addEventListener(event, handler) { this.listeners[event] = handler; } });
const settle = () => new Promise(resolve => setImmediate(resolve));
(async () => {
    const asunto = element('Comprobante'), cuerpo = element('Contenido redactado por el usuario.'), periodo = element('Enero');
    const empleado = element('1'), tipo = element('comunicados'), grupo = element(), dependencia = element(), adjunto = element();
    for (const [name, item] of Object.entries({ Asunto: asunto, Cuerpo: cuerpo, Periodo: periodo, EmpleadoId: empleado, Tipo: tipo, Grupo: grupo, DependenciaId: dependencia })) item.name = name;
    const output = Object.fromEntries(['address', 'subject', 'body', 'state'].map(key => ['[data-preview-' + key + ']', element()]));
    const preview = { querySelector: selector => output[selector] };
    const saludo = element();
    const fields = { '[name="Asunto"]': asunto, '[name="Cuerpo"]': cuerpo, '[name="Periodo"]': periodo, '[name="EmpleadoId"]': empleado, '[name="Tipo"]': tipo, '[name="Grupo"][type="checkbox"]': grupo, '[name="DependenciaId"]': dependencia, '[name="Adjunto"]': adjunto, '[data-editor-preview]': preview, '[data-composer-greeting]': saludo };
    const form = { dataset: { previewUrl: '/TalentoHumano/Comunicaciones/VistaPrevia' }, listeners: {}, querySelector: selector => fields[selector], addEventListener(name, handler) { this.listeners[name] = handler; } };
    const elements = { 'plantillas-comunicacion': { textContent: JSON.stringify([{ Codigo: 'comunicados', Individual: false, Asunto: 'Comunicado', Cuerpo: 'Texto de plantilla.' }, { Codigo: 'nomina', Individual: true, Asunto: 'Comprobante', Cuerpo: 'Información de nómina.' }]) }, 'cargar-plantilla': element(), 'opcion-grupo': element(), 'destino-individual': element(), 'destino-grupo': element() };
    const requests = [];
    vm.runInNewContext(source, {
        document: { querySelector: selector => selector === '[data-communication-editor]' ? form : null, getElementById: id => elements[id] },
        window: { confirm: () => true }, location: { origin: 'http://localhost' }, URL, URLSearchParams, AbortController,
        fetch: (url, options) => new Promise(resolve => requests.push({ url, options, resolve }))
    });
    const respond = (index, nombre, correo) => requests[index].resolve({ ok: true, json: async () => ({ nombre, correo, mensaje: 'Ficha cargada.', total: 1, listo: true }) });
    respond(0, 'Ana María Pérez', 'ana@example.invalid'); await settle();
    assert.equal(saludo.textContent, 'Saludo automático: Hola, Ana María Pérez.');
    assert.equal(output['[data-preview-subject]'].textContent, 'Comprobante · Enero');
    assert.equal(output['[data-preview-body]'].textContent, 'Hola, Ana María Pérez.\n\nPeríodo: Enero\n\nContenido redactado por el usuario.');
    periodo.value = 'Primera quincena de febrero 2027'; periodo.listeners.input();
    assert(output['[data-preview-subject]'].textContent.endsWith(periodo.value));
    assert.equal(cuerpo.value, 'Contenido redactado por el usuario.', 'cambiar el período no sobrescribe lo escrito');
    periodo.value = ''; periodo.listeners.input();
    assert.equal(output['[data-preview-subject]'].textContent, 'Comprobante');
    empleado.value = '2'; form.listeners.change({ target: empleado });
    empleado.value = '3'; form.listeners.change({ target: empleado });
    respond(2, 'Luis Torres', 'luis@example.invalid'); await settle();
    respond(1, 'Nombre anterior', 'anterior@example.invalid'); await settle();
    assert(output['[data-preview-address]'].textContent.includes('Luis Torres'), 'una consulta anterior no cambia al destinatario más reciente');
    cuerpo.value = 'Hola, {NOMBRE}. Texto personalizado.'; cuerpo.listeners.input();
    assert.equal(output['[data-preview-body]'].textContent, 'Hola, Luis Torres. Texto personalizado.');
    assert.equal(output['[data-preview-state]'].textContent, 'Ficha cargada.');
    cuerpo.value = 'Falta {FECHA}'; cuerpo.listeners.input();
    assert(output['[data-preview-state]'].textContent.includes('campos pendientes'));
    grupo.checked = true; tipo.value = 'nomina'; form.listeners.change({ target: tipo });
    assert.equal(grupo.checked, false); assert.equal(grupo.disabled, true, 'nómina conserva la selección individual');
    elements['cargar-plantilla'].listeners.click();
    assert.equal(cuerpo.value, 'Información de nómina.'); assert.equal(empleado.value, '3');
    console.log('OK: nombre real, período libre, texto conservado, cambio de colaborador, respuestas fuera de orden y privacidad de nómina.');

    const recipient = element(); recipient.selectedOptions = [{ dataset: { nombre: 'Ana Pérez', correo: 'ana@example.invalid' } }];
    const detailFields = { '[data-detail-content]': { textContent: JSON.stringify({ Asunto: 'Información de {NOMBRE}', Cuerpo: 'Mensaje general.' }) }, '[data-preview-recipient]': recipient, '[data-detail-address]': element(), '[data-detail-subject]': element(), '[data-detail-body]': element() };
    const detail = { querySelector: selector => detailFields[selector] };
    vm.runInNewContext(source, { document: { querySelector: selector => selector === '[data-communication-detail]' ? detail : null } });
    assert.equal(detailFields['[data-detail-subject]'].textContent, 'Información de Ana Pérez');
    recipient.selectedOptions = [{ dataset: { nombre: 'Luis Torres', correo: 'luis@example.invalid' } }]; recipient.listeners.change();
    assert.equal(detailFields['[data-detail-body]'].textContent, 'Hola, Luis Torres.\n\nMensaje general.');
    assert.equal(detailFields['[data-detail-address]'].textContent, 'luis@example.invalid');
    console.log('OK: el detalle muestra el saludo, asunto y correo del destinatario elegido.');
})().catch(error => { console.error(error); process.exitCode = 1; });
