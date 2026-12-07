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
  check(await evaluate('!!document.querySelector(".login-company-identity h1")'),'Login muestra la identidad institucional');
  check(await evaluate('const logo=document.querySelector(".login-company-logo img");!logo||(logo.complete&&logo.naturalWidth>0&&logo.clientWidth>=140)'),'Logo institucional visible, amplio y sin deformación');
  check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Login sin desbordamiento');
  await screenshot('login-institucional');
  await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
  await until('location.pathname === "/" && document.readyState === "complete"');
  for (const route of ['/','/Home/Dashboard','/TalentoHumano/Panel']) {
    await go(route);
    if(route==='/')check(await evaluate('document.querySelector(".dashboard-shortcuts")!==null&&!document.querySelector("[data-dashboard=general]")&&document.querySelector(".dashboard-hero .dashboard-overline").textContent.includes("PANEL PRINCIPAL")'),'Panel principal dedicado al espacio de trabajo');
    if(route==='/Home/Dashboard')check(await evaluate('document.querySelector("[data-dashboard=general]")!==null&&document.querySelector("h1").textContent==="Dashboard general"&&!document.querySelector(".dashboard-shortcuts")&&document.body.textContent.includes("Distribución de contratos")'),'Dashboard general con indicadores y contenido distinto al panel');
    check(await evaluate('getComputedStyle(document.querySelector(".executive-dashboard")).display==="grid"&&getComputedStyle(document.querySelector(".dashboard-hero")).backgroundImage.includes("gradient")'),'Estilos completos del dashboard: '+route);
    check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Escritorio sin desbordamiento: '+route);
    await screenshot(route==='/TalentoHumano/Panel'?'th-escritorio':'inicio-escritorio');
    await evaluate('document.getElementById("themeToggle").click();true');
    check(await evaluate('document.documentElement.dataset.bsTheme==="dark"'),'Tema oscuro: '+route);
    await screenshot(route==='/TalentoHumano/Panel'?'th-oscuro':'inicio-oscuro');
    await evaluate('document.getElementById("themeToggle").click();true');
    await viewport(390,844,true);
    check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Móvil sin desbordamiento: '+route);
    await screenshot(route==='/TalentoHumano/Panel'?'th-movil':'inicio-movil');
    await viewport(1440,1000);
  }
  check(await evaluate('document.querySelector(".executive-dashboard")!==null'),'Panel de Talento Humano disponible');
  check(errors.length===0,'Sin errores JavaScript');
  console.log('RESULTADO: login institucional y dashboards verificados en escritorio, móvil y tema oscuro.');
  ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});