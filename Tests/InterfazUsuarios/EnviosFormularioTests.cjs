const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const listeners = {}, timers = [], forms = [];
const document = {
  documentElement: { dataset: {} }, getElementById: () => null, querySelector: () => null,
  querySelectorAll: selector => selector === 'form[data-submitting]' ? forms.filter(f => f.dataset.submitting) : [],
  addEventListener: (name, handler) => { listeners[name] = handler; }
};
const window = { addEventListener: (name, handler) => { listeners[name] = handler; } };
vm.runInNewContext(fs.readFileSync('wwwroot/js/site.js', 'utf8'), { document, window, URL, localStorage: { setItem() {} }, location: { href: 'http://localhost/TalentoHumano/Empleados/Registrar', origin: 'http://localhost', pathname: '/TalentoHumano/Empleados/Registrar' }, setTimeout: handler => timers.push(handler) });
function form(action = 'http://localhost/TalentoHumano/Empleados/Registrar') {
  const value = { dataset: {}, method: 'post', action, noValidate: false, checkValidity: () => true, getAttribute: () => null, hasAttribute: () => false, setAttribute() {}, removeAttribute() {} };
  forms.push(value); return value;
}
const button = { name: 'continuar', value: 'contrato', dataset: {}, getAttribute: () => null, hasAttribute: () => false, setAttribute() {} };
function submit(target, submitter = button) {
  const event = { target, submitter, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } };
  listeners.submit(event); return event;
}
const flush = () => { while (timers.length) timers.shift()(); };
const main = form();
assert.equal(submit(main).defaultPrevented, false);
assert.equal(submit(main).defaultPrevented, true, 'bloquea el segundo envío, incluso antes del temporizador');
flush();
assert.equal(button.name, 'continuar'); assert.equal(button.value, 'contrato'); assert.notEqual(button.disabled, true, 'conserva la acción elegida del botón con nombre');
listeners.pageshow(); assert.equal(submit(main).defaultPrevented, false, 'permite enviar al volver con el navegador'); flush();
const ajax = form(); const cancelled = submit(ajax); cancelled.preventDefault(); flush();
assert.equal(submit(ajax).defaultPrevented, false, 'un manejador AJAX puede cancelar y liberar el envío'); flush();
const draft = form(); draft.checkValidity = () => false;
assert.equal(submit(draft, { ...button, formNoValidate: true }).defaultPrevented, false); flush();
assert.equal(draft.dataset.submitting, 'true', 'protege el guardado parcial que omite campos obligatorios');
const download = form('http://localhost/TalentoHumano/Reportes/Exportar');
submit(download); assert.equal(submit(download).defaultPrevented, false, 'permite solicitar más de una descarga');
console.log('OK: envíos únicos, botones de continuidad, borradores, AJAX, descargas y regreso del navegador.');
