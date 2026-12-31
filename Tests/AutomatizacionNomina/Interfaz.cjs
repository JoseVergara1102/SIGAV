// Navegador local mediante CDP; no instala paquetes ni modifica datos.
const fs = require('node:fs');
const path = require('node:path');
const base = 'http://127.0.0.1:5216';
const cdp = process.argv[2] || 'http://127.0.0.1:9234';
const output = path.resolve('artifacts/automatizacion-ui');
const session = JSON.parse(fs.readFileSync(path.join(output, 'sesion.json'), 'utf8'));
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
  const pages = await (await fetch(cdp + '/json/list')).json();
  const socket = new WebSocket(pages.find(p => p.type === 'page').webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  let next = 0;
  const pending = new Map(), errors = [];
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.id) { const task = pending.get(message.id); pending.delete(message.id); message.error ? task.reject(new Error(message.error.message)) : task.resolve(message.result); }
    if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
  const evaluate = async expression => {
    const result = await send('Runtime.evaluate', { expression: '(async()=>{' + expression + '})()', returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const check = (valid, message) => { if (!valid) throw new Error(message); console.log('OK: ' + message); };
  await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
  const separator = session.Cookie.indexOf('=');
  await send('Network.setCookie', { name: session.Cookie.slice(0, separator), value: session.Cookie.slice(separator + 1), url: base, httpOnly: true });
  async function go(route) {
    await send('Page.navigate', { url: base + route });
    for (let n = 0; n < 120; n++) {
      await sleep(150);
      if (await evaluate(`return location.pathname === ${JSON.stringify(route.split('?')[0])} && document.readyState === 'complete' && !!document.querySelector('#institutionalMenu');`)) return;
    }
    throw new Error('No cargó ' + route);
  }
  async function screenshot(name) {
    const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
    fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
  }
  await send('Emulation.setDeviceMetricsOverride', { width: 1540, height: 1020, deviceScaleFactor: 1, mobile: false });
  const rutas = { automatica: '/Nomina/Automatica?periodoId=' + session.PeriodoId, condiciones: '/Nomina/Condiciones?empresaId=' + session.EmpresaId, ausencias: '/Nomina/Ausencias', historial: '/Nomina/Historial', retiro: `/Nomina/Retiro?contratoId=${session.ContratoId}&retiro=2027-06-30&causa=SinJustaCausa&diasVacaciones=22.5` };
  for (const [name, route] of Object.entries(rutas)) { await go(route); check(await evaluate("return !!document.querySelector('h1') && document.documentElement.scrollWidth <= innerWidth + 2;"), 'Escritorio sin desbordes: ' + name); await screenshot(name + '-escritorio'); }
  check(await evaluate("return document.querySelectorAll('#nm-retiro tbody tr').length === 5;"), 'El retiro muestra sus cinco conceptos');
  await go(rutas.condiciones); await evaluate("document.querySelector('#nm-condiciones details summary').click();");
  check(await evaluate("return !!document.querySelector('#nm-condiciones details[open] form') && document.documentElement.scrollWidth <= innerWidth + 2;"), 'La edición por contrato se despliega');
  await screenshot('condiciones-edicion');
  await go(rutas.automatica); await evaluate("const i=document.querySelector('[data-nm-filter]');i.value='SinCoincidencia';i.dispatchEvent(new Event('input',{bubbles:true}));");
  check(await evaluate("return [...document.querySelectorAll('#nm-propuesta tbody tr')].every(r=>r.hidden);"), 'La búsqueda filtra la propuesta');
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
  for (const [name, route] of Object.entries(rutas)) { await go(route); check(await evaluate('return document.documentElement.scrollWidth <= innerWidth + 2;'), 'Móvil sin desbordes: ' + name); await screenshot(name + '-movil'); }
  check(errors.length === 0, 'La interacción no genera errores de JavaScript');
  socket.close();
  fs.writeFileSync(path.join(output, 'detener'), 'terminar');
  console.log('RESULTADO: interfaz de Nómina verificada en escritorio y móvil. Capturas en artifacts/automatizacion-ui.');
})().catch(error => { console.error(error.message); process.exit(1); });
