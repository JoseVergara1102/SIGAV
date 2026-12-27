const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { pathToFileURL } = require('node:url');
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
const chromium = 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const output = path.resolve('artifacts/integracion-tickets-ui');
const port = 9267;
(async () => {
  console.log('Iniciando prueba local del formulario de tickets.');
  if (!fs.existsSync(path.join(output, 'formulario.html'))) throw new Error('Primero ejecuta la prueba de integración para exportar el formulario.');
  const child = spawn(chromium, ['--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check', '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=' + port, '--user-data-dir=' + path.join(output, 'perfil-' + Date.now()), 'about:blank'], { windowsHide: true, stdio: 'ignore' });
  let ws;
  try {
    let target;
    for (let n = 0; n < 50; n++) {
      try { const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json(); target = list.find(t => t.type === 'page'); if (target) break; } catch {}
      await delay(100);
    }
    if (!target) throw new Error('No se pudo abrir Chromium para la prueba local.');
    ws = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
    let sequence = 0; const pending = new Map(); const errors = [];
    ws.onmessage = ({ data }) => { const message = JSON.parse(data); if (message.id) { const p = pending.get(message.id); if (p) { pending.delete(message.id); message.error ? p.reject(new Error(message.error.message)) : p.resolve(message.result); } } if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.text); };
    ws.onclose = () => { for (const p of pending.values()) p.reject(new Error('Chromium cerró la conexión de pruebas.')); pending.clear(); };
    const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++sequence; const timer = setTimeout(() => { pending.delete(id); reject(new Error('Tiempo agotado: ' + method)); }, 10000); pending.set(id, { resolve: value => { clearTimeout(timer); resolve(value); }, reject: error => { clearTimeout(timer); reject(error); } }); ws.send(JSON.stringify({ id, method, params })); });
    const evaluate = async expression => { const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true }); if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text); return result.result.value; };
    const check = (ok, text) => { if (!ok) throw new Error(text); console.log('OK: ' + text); };
    await send('Runtime.enable'); await send('Page.enable');
    // La prueba local no consulta servicios HTTP; la prioridad se verifica en MesaServiciosTests.
    await send('Page.addScriptToEvaluateOnNewDocument', { source: 'window.fetch=async()=>({redirected:false,ok:true,json:async()=>({calculada:false,prioridad:"Prueba local",respuestaMinutos:60,resolucionMinutos:480})});' });
    await send('Page.navigate', { url: pathToFileURL(path.join(output, 'formulario.html')).href });
    for (let n = 0; n < 50; n++) { if (await evaluate('document.readyState === "complete" && !!document.querySelector("[data-ticket-area]")')) break; await delay(100); }
    await evaluate(`window.area=document.querySelector('[data-ticket-area]'); window.category=document.querySelector('[data-ticket-category]'); window.sede=document.querySelector('[data-ticket-sede]'); window.dep=document.querySelector('[data-ticket-dependencia]'); area.value=[...area.options].find(o=>o.dataset.codigo==='TH').value; area.dispatchEvent(new Event('change'));`);
    check(await evaluate(`dep.value===area.selectedOptions[0].dataset.dependencia && dep.disabled && sede.disabled`), 'Talento Humano selecciona y bloquea su dependencia y sede');
    check(await evaluate(`[...category.options].filter(o=>o.value).every(o=>o.dataset.area===area.value)`), 'Solo se muestran servicios del área seleccionada');
    await evaluate(`category.value=[...category.options].find(o=>o.textContent.includes('Desprendible')).value; category.dispatchEvent(new Event('change'));`);
    check(await evaluate(`!document.querySelector('[data-ticket-campo="periodo"]').hidden && document.querySelector('[name="Entrada.PeriodoSolicitado"]').required && document.querySelector('[data-ticket-referencia]').hidden`), 'Nómina muestra el período requerido y oculta la referencia de equipo');
    await evaluate(`category.value=[...category.options].find(o=>o.textContent==='Vacaciones').value; category.dispatchEvent(new Event('change'));`);
    check(await evaluate(`!document.querySelector('[data-ticket-campo="fechas"]').hidden && document.querySelector('[name="Entrada.FechaDesde"]').required && document.querySelector('[name="Entrada.PeriodoSolicitado"]').disabled`), 'Vacaciones pide fechas y deshabilita los campos de nómina');
    await evaluate(`category.value=[...category.options].find(o=>o.textContent==='Certificado laboral').value; category.dispatchEvent(new Event('change'));`);
    check(await evaluate(`!document.querySelector('[data-ticket-campo="documento"]').hidden && !document.querySelector('[name="Entrada.DirigidoA"]').required`), 'Certificado laboral muestra el destinatario opcional');
    await evaluate(`area.value=[...area.options].find(o=>o.dataset.codigo==='SIS').value; area.dispatchEvent(new Event('change'));`);
    check(await evaluate(`dep.value===area.selectedOptions[0].dataset.dependencia && dep.disabled && document.querySelector('[data-ticket-contexto]').hidden && !document.querySelector('[data-ticket-referencia]').hidden && category.value===''`), 'Cambiar a Sistemas actualiza la dependencia, limpia la categoría y muestra la referencia técnica');
    await evaluate(`
      const original=document.querySelector('[data-ticket-form]');
      const nuevo=document.createElement('form');nuevo.setAttribute('data-ticket-form','');
      nuevo.innerHTML='<select data-ticket-area><option value="1">A</option><option value="2">B</option></select><select data-ticket-category><option value="">Seleccionar</option><option value="10" data-area="1">Servicio A</option><option value="20" data-area="2">Servicio B</option></select>';
      original.replaceWith(nuevo);document.dispatchEvent(new CustomEvent('sigav:content-updated'));
      window.nuevo=nuevo;
    `);
    check(await evaluate(`nuevo.querySelector('[data-ticket-category]').options.length===2 && nuevo.querySelector('[data-ticket-category]').options[1].value==='10'`), 'Los formularios renovados conservan el filtro de servicios por área');
    await evaluate(`document.dispatchEvent(new CustomEvent('sigav:content-updated'));const a=nuevo.querySelector('[data-ticket-area]');a.value='2';a.dispatchEvent(new Event('change'));`);
    check(await evaluate(`nuevo.querySelector('[data-ticket-category]').options.length===2 && nuevo.querySelector('[data-ticket-category]').options[1].value==='20'`), 'Reinicializar no pierde categorías de otras áreas ni duplica manejadores');
    check(errors.length === 0, 'El formulario funciona sin errores JavaScript');
    console.log('Pruebas de navegador aprobadas sin enviar formularios ni crear tickets.');
  } finally { if (ws) ws.close(); child.kill(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
