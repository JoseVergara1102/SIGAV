// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5196';
const cdp = process.argv[3] || 'http://127.0.0.1:9241';
const output = path.resolve(process.argv[4] || 'artifacts/th-administracion');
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
  await send('Page.enable');await send('Runtime.enable');await send('Network.clearBrowserCookies');await viewport(1440,1000);
  await go('/Cuenta/Login');await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');await until('location.pathname==="/"&&document.readyState==="complete"');
  await go('/TalentoHumano/Empleados');
  check(await evaluate('!!document.querySelector(\'a[href*="/TalentoHumano/Administracion/Editar"]\')&&!!document.querySelector(\'a[href*="/TalentoHumano/Administracion/Eliminar"]\')'),'Botones administrativos junto al colaborador');
  const employeeEdit=await evaluate('document.querySelector(\'a[href*="/TalentoHumano/Administracion/Editar"]\').getAttribute("href")');
  await go(employeeEdit);
  check(await evaluate('document.querySelector(\'input[readonly][aria-readonly="true"]\')&&!document.querySelector(\'[name="valores[Codigo]"]\')'),'Código protegido');
  check(await evaluate('!!document.querySelector(\'[name="valores[Nombres]"]\')&&!!document.querySelector(\'[name="valores[FechaIngreso]"]\')&&!!document.querySelector(\'[name="valores[Activo]"]\')'),'Edición de datos, fechas y estado');
  await evaluate('document.querySelector(\'[data-rel-open="CargoId"]\').click();true');
  await until('document.getElementById("thAdminModal").classList.contains("show")&&document.querySelectorAll("#thAdminResultados button").length>0');
  check(await evaluate('document.querySelectorAll("#thAdminResultados button").length>0'),'Búsqueda modal de asociaciones funcional');
  await until('!bootstrap.Modal.getInstance(document.getElementById("thAdminModal"))._isTransitioning');await evaluate('document.querySelector("#thAdminModal [data-bs-dismiss=modal]").click();true');await until('!document.getElementById("thAdminModal").classList.contains("show")&&!bootstrap.Modal.getInstance(document.getElementById("thAdminModal"))._isTransitioning');
  await evaluate('document.querySelector(\'[data-rel-open="UsuarioId"]\').click();true');await until('document.getElementById("thAdminModal").classList.contains("show")&&document.getElementById("thAdminEstado").textContent!=="Buscando…"');
  check(await evaluate('!!document.querySelector(\'[data-rel-clear="UsuarioId"]\')'),'Cuenta del portal se puede vincular más adelante');
  await go('/TalentoHumano/Administracion');check(await evaluate('document.querySelectorAll("#tipo option").length===31'),'Cobertura de 31 tipos de registro');
  await go('/TalentoHumano/Catalogos/Cargos');
  check(await evaluate('!!document.querySelector(\'a[href*="/Administracion/Eliminar"]\')'),'Cargos incluyen eliminar');
  const deletePage=await evaluate('document.querySelector(\'a[href*="/Administracion/Eliminar"]\').getAttribute("href")');
  await go(deletePage);check(await evaluate('!!document.querySelector(\'input[name=confirmacion][pattern="ELIMINAR"]\')&&!!document.querySelector("table tbody tr")'),'Eliminación muestra alcance y exige confirmación');
  const pages=['/TalentoHumano/Administracion','/TalentoHumano/Administracion?tipo=ThCertificado','/TalentoHumano/Administracion?tipo=ThAusencia','/TalentoHumano/Empleados','/TalentoHumano/Catalogos/Cargos',employeeEdit,deletePage];
  for(const width of [1440,390]){await viewport(width,width===390?844:1000,width===390);for(const route of pages){await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento '+width+'px '+route);}await go(employeeEdit);await screenshot('editor-'+width);}
  check(errors.length===0,'Sin errores JavaScript');ws.close();console.log('RESULTADO: administración de Talento Humano en navegador aprobada.');
})().catch(e=>{console.error(e);process.exitCode=1;});