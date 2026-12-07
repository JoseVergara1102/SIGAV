// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5196';
const cdp = process.argv[3] || 'http://127.0.0.1:9232';
const output = path.resolve(process.argv[4] || 'artifacts/talento-humano');
const sleep = ms => new Promise(r => setTimeout(r, ms));
(async () => {
  fs.mkdirSync(output, { recursive: true });
  const targets = await (await fetch(cdp + '/json/list')).json();
  const target = targets.find(t => t.type === 'page');
  if (!target) throw new Error('No hay una pagina disponible en Chromium.');
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  let id = 0; const pending = new Map(); const errors = [];
  ws.onmessage = ({ data }) => {
    const msg = JSON.parse(data);
    if (msg.id) { const p = pending.get(msg.id); if (p) { pending.delete(msg.id); msg.error ? p.reject(new Error(msg.error.message)) : p.resolve(msg.result); } }
    if (msg.method === 'Runtime.exceptionThrown') errors.push(msg.params.exceptionDetails.exception?.description || msg.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const key = ++id; pending.set(key, { resolve, reject }); ws.send(JSON.stringify({ id: key, method, params })); });
  const evaluate = async expression => {
    const result = await send('Runtime.evaluate', { expression: '{' + expression + '}', awaitPromise: true, returnByValue: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const check = (ok, msg) => { if (!ok) throw new Error(msg); console.log('OK: ' + msg); };
  async function until(expression) {
    for (let n = 0; n < 100; n++) { if (await evaluate(expression)) return; await sleep(100); }
    throw new Error('Tiempo agotado esperando ' + expression);
  }
  async function go(url) {
    await send('Page.navigate', { url: base + url });
    await until('document.readyState === "complete" && location.pathname === ' + JSON.stringify(new URL(url, base).pathname));
    await sleep(150);
  }
  async function viewport(width, height, mobile = false) {
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile });
    await sleep(300);
  }
  async function screenshot(name) {
    const size = await send('Page.getLayoutMetrics');
    const width = size.cssLayoutViewport.clientWidth;
    const height = Math.min(2500, size.cssContentSize.height);
    const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width, height, scale: 1 } });
    fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
  }
  await send('Page.enable'); await send('Runtime.enable'); await send('Network.clearBrowserCookies');
  await viewport(1440,1000);await go('/Cuenta/Login');
  await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
  await until('location.pathname === "/" && document.readyState === "complete"');
  const routes=['/TalentoHumano/Novedades','/TalentoHumano/Novedades/Registrar','/TalentoHumano/Vacaciones','/TalentoHumano/Vacaciones/Registrar','/TalentoHumano/Prestamos','/TalentoHumano/Prestamos/Registrar','/TalentoHumano/Certificados','/TalentoHumano/Certificados/Registrar'];
  for(const route of routes){
    await go(route);
    check(await evaluate('!document.body.innerText.includes("An unhandled exception")&&document.querySelector("h1")!==null'),'Pantalla de gestión laboral disponible: '+route);
    check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento en escritorio: '+route);
    if(route.endsWith('/Registrar'))await screenshot(route.split('/')[2]+'-registro');
    await viewport(390,844,true);
    check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento en móvil: '+route);
    await viewport(1440,1000);
  }
  await go('/TalentoHumano/Novedades/Registrar');
  check(await evaluate('[...document.querySelector("#MotivoId").options].some(o=>o.text.includes("Calamidad familiar"))&&[...document.querySelector("#MotivoId").options].some(o=>o.text==="Incapacidad")'),'Motivos de calamidad e incapacidad disponibles en formulario');
  await go('/TalentoHumano/Certificados/Registrar');
  const empleado=await evaluate('(async()=>{const r=await fetch("/TalentoHumano/ColaboradoresBusqueda/Buscar?modulo=th.certificados&q=JO&soloActivos=false");const datos=await r.json();return datos.items[0]?.id;})()');
  if(empleado){
    await go('/TalentoHumano/Certificados/Registrar?empleadoId='+empleado+'&tipo=Certificado%20laboral');
    check(await evaluate('!!document.getElementById("Contenido")&&!!document.getElementById("Firmante")&&document.getElementById("empleadoId").value!==""'),'Borrador laboral con colaborador seleccionado y firmante');
    await screenshot('certificado-borrador');
    await viewport(390,844,true);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Borrador de certificado adaptable a móvil');await viewport(1440,1000);
  }
  await go('/TalentoHumano/Panel');
  check(await evaluate('document.querySelectorAll(".laboral-service").length===4'),'Los cuatro servicios laborales aparecen en el dashboard');
  await screenshot('gestion-laboral-dashboard');
  check(errors.length===0,'Sin errores JavaScript en gestión laboral');
  console.log('RESULTADO: formularios de gestión laboral, navegación y adaptación móvil aprobados.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});