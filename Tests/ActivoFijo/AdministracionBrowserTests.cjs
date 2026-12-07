// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5198';
const cdp = process.argv[3] || 'http://127.0.0.1:9240';
const output = path.resolve(process.argv[4] || 'artifacts/administracion');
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
  for(const suffix of ['','Mantenimiento','Biomedica']){
    await go('/ActivoFijo/Catalogos'+suffix);
    check(await evaluate('!!document.querySelector(\'a[href*="Administracion'+suffix+'/Eliminar"]\')'),'Eliminar catálogo conserva área '+suffix);
    check(await evaluate('!!document.querySelector(\'nav[aria-label="Herramientas del área de activo fijo"] a[href="/ActivoFijo/Salidas'+suffix+'"]\')'),'Acceso a salidas en su área '+suffix);
    await go('/ActivoFijo/Administracion'+suffix+'?tipo=AfProveedor');
    check(await evaluate('document.querySelector("h1").textContent.includes("Administrar registros")'),'Administración de '+suffix);
    await go('/ActivoFijo/Salidas'+suffix+'/Registrar');
    check(await evaluate('!!document.querySelector("[data-af-picker]")'),'Salidas buscan equipos en modal '+suffix);
    await evaluate('document.querySelector("[data-af-open]").click();true');await until('document.getElementById("afEquipoModal").classList.contains("show")');
    check(await evaluate('document.querySelector("[data-af-picker]").dataset.modulo.endsWith(".salidas")'),'Permiso propio para búsqueda de salidas');
  }
  await go('/Configuracion/Roles');check(await evaluate('!!document.querySelector(\'a[href*="/Roles/Editar"]\')&&!!document.querySelector(\'a[href*="/Roles/Eliminar"]\')'),'Acciones de administrador en roles');
  const editRole=await evaluate('document.querySelector(\'a[href*="/Roles/Editar"]\').getAttribute("href")');
  await go(editRole);check(await evaluate('!!document.querySelector("input[name=estado]")'),'Roles permiten desactivar');
  const routes=['/Configuracion/Roles','/ActivoFijo/Catalogos','/ActivoFijo/CatalogosMantenimiento','/ActivoFijo/CatalogosBiomedica','/ActivoFijo/Administracion?tipo=AfEquipo','/ActivoFijo/AdministracionBiomedica?tipo=AfProveedor','/ActivoFijo/Salidas','/ActivoFijo/SalidasMantenimiento/Registrar','/ActivoFijo/SalidasBiomedica/Registrar'];
  for(const width of [1440,390]){await viewport(width,width===390?844:1000,width===390);for(const route of routes){await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento '+width+'px '+route);}await screenshot('administracion-'+width);}
  check(errors.length===0,'Sin errores JavaScript');
  ws.close();console.log('RESULTADO: navegador de administración y salidas aprobado.');
})().catch(e=>{console.error(e);process.exitCode=1;});