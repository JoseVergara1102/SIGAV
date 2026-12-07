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
  await viewport(1440,1000); await go('/Cuenta/Login');
  await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
  await until('location.pathname === "/" && document.readyState === "complete"');
  await go('/TalentoHumano/Panel');
  check(await evaluate('document.body.innerText.includes("Talento humano") || document.body.innerText.includes("Talento Humano")'),'Panel de Talento Humano autenticado');
  check(await evaluate('document.documentElement.scrollWidth <= innerWidth+1'),'Panel sin desbordamiento en escritorio');
  await screenshot('panel-th-escritorio');
  await go('/Configuracion/Institucion');
  check(await evaluate('["CodigoPrestador","Nit","Direccion","Telefono","Web","Email","ArchivoLogo"].every(id=>document.getElementById(id))'),'Información institucional con contacto, prestador y logo');
  await screenshot('informacion-institucional');
  await go('/TalentoHumano/Ausentismo/Registrar');
  check(await evaluate('!!document.getElementById("Horas") && Number(document.getElementById("Horas").dataset.valRangeMin)===0.01'),'Validación decimal de horas disponible');
  await evaluate('document.getElementById("themeToggle").click();true');
  await go('/TalentoHumano/Panel');
  check(await evaluate('document.documentElement.dataset.bsTheme === "dark"'),'Tema oscuro conservado en Talento Humano');
  await screenshot('panel-th-oscuro');
  await evaluate('document.getElementById("themeToggle").click();true');
  await viewport(390,844,true);
  for(const route of ['/TalentoHumano/Panel','/TalentoHumano/Portal','/TalentoHumano/Turnos','/TalentoHumano/Empleados/Registrar','/TalentoHumano/Ausentismo/Registrar','/TalentoHumano/Candidatos/NuevaVacante']){
    await go(route);
    check(await evaluate('document.documentElement.scrollWidth <= innerWidth+1'),'Vista móvil adaptable: '+route);
    if(route.endsWith('/Panel'))await screenshot('panel-th-movil');
    if(route.endsWith('/Portal'))await screenshot('portal-movil');
  }
  await viewport(1440,1000);await go('/TalentoHumano/Empleados/Reporte');
  check(await evaluate('!!document.querySelector(".report-header") || !!document.querySelector(".report-brand") || document.body.innerText.includes("Código del prestador")'),'Cabecera institucional imprimible');
  await screenshot('reporte-colaboradores');
  const pdf=await send('Page.printToPDF',{printBackground:true,preferCSSPageSize:true,displayHeaderFooter:false});
  const bytes=Buffer.from(pdf.data,'base64');check(bytes.subarray(0,4).toString()==='%PDF'&&bytes.length>1000,'PDF generado por impresión del navegador');
  fs.writeFileSync(path.join(output,'reporte-colaboradores.pdf'),bytes);
  check(errors.length===0,'Sin errores JavaScript');
  console.log('RESULTADO: interfaz adaptable, identidad institucional e impresión PDF aprobadas.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});

