// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5195';
const cdp = process.argv[3] || 'http://127.0.0.1:9231';
const output = path.resolve(process.argv[4] || 'artifacts/interfaz');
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
  await send('Page.enable'); await send('Runtime.enable');
  await send('Network.clearBrowserCookies');
  await viewport(1440, 1100);
  await go('/Cuenta/Login'); await screenshot('login');
  if (await evaluate('!!document.querySelector("input[name=usuario]")')) {
    await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
    await until('location.pathname === "/" && document.readyState === "complete"');
    await sleep(250);
  } else await go('/');
  check(await evaluate('!!document.getElementById("sidebar") && !!document.getElementById("themeToggle")'), 'Dashboard autenticado carga sidebar y topbar');
  await evaluate('document.documentElement.dataset.bsTheme="light";localStorage.setItem("sigav.theme","light");true');
  if (await evaluate('document.documentElement.dataset.sidebar === "collapsed"')) await evaluate('document.getElementById("sidebarToggle").click();true');
  await sleep(300); await screenshot('escritorio');
  check(await evaluate('document.documentElement.scrollWidth <= innerWidth + 1'), 'Escritorio sin desplazamiento horizontal');
  await evaluate('document.getElementById("sidebarToggle").click();true'); await sleep(280);
  check(await evaluate('Math.round(document.querySelector(".sidebar").getBoundingClientRect().width)===80'), 'Sidebar contraído muestra columna de iconos');
  await go('/Configuracion/Usuarios');
  check(await evaluate('document.documentElement.dataset.sidebar === "collapsed"'), 'Estado contraído se conserva al navegar');
  await evaluate('document.getElementById("sidebarToggle").click();true'); await sleep(280);
  await evaluate('const s=document.getElementById("moduleSearch");s.value="seguridad";s.dispatchEvent(new Event("input",{bubbles:true}));true');
  check(await evaluate(`!document.querySelector('[data-code="cal.seguridad"]').hidden && document.querySelector('[data-code="inicio"]').hidden`), 'Buscador encuentra descendientes y filtra otros módulos');
  await evaluate('const s=document.getElementById("moduleSearch");s.value="";s.dispatchEvent(new Event("input",{bubbles:true}));true');
  await evaluate('document.getElementById("themeToggle").click();true');
  await go('/');
  check(await evaluate('document.documentElement.dataset.bsTheme === "dark"'), 'Tema oscuro se conserva al navegar');
  await screenshot('oscuro');
  await evaluate('document.getElementById("themeToggle").click();true');
  await viewport(820, 1000);
  check(await evaluate('document.querySelector(".sidebar").getBoundingClientRect().right<=1 && document.querySelector(".sidebar").hasAttribute("inert")'), 'Tableta usa sidebar fuera del área de trabajo');
  await evaluate('document.getElementById("sidebarToggle").click();true'); await sleep(280);
  check(await evaluate('document.body.classList.contains("sidebar-open") && !document.querySelector(".sidebar").hasAttribute("inert")'), 'Menú móvil se abre con overlay');
  await send('Input.dispatchKeyEvent', { type: 'keyDown', key: 'Escape', code: 'Escape' });
  check(await evaluate('!document.body.classList.contains("sidebar-open")'), 'Escape cierra el menú');
  await viewport(390, 844, true); await go('/');
  check(await evaluate('document.documentElement.scrollWidth <= innerWidth + 1'), 'Dashboard móvil sin desbordamiento horizontal');
  await screenshot('movil');
  await evaluate('document.getElementById("sidebarToggle").click();true'); await sleep(280); await screenshot('movil-menu');
  await evaluate('document.querySelector(".sidebar-overlay").click();true');
  await go('/Configuracion/Usuarios/Registrar');
  check(await evaluate('document.documentElement.scrollWidth <= innerWidth + 1'), 'Formulario de usuarios adaptable a móvil');
  await viewport(1440, 1100); await go('/Configuracion/Modulos');
  const editor = await evaluate(`new URL(document.querySelector('a[aria-label="Editar Configuración"]').href).pathname`);
  await go(editor);
  await evaluate('document.querySelector(".main-content form button[type=submit]").click();true'); await sleep(350);
  check(await evaluate('document.getElementById("confirmModal").classList.contains("show")'), 'Los cambios de configuración requieren confirmación visual');
  await evaluate('document.querySelector("#confirmModal [data-bs-dismiss=modal]").click();true'); await sleep(300);
  await go('/');
  check(errors.length === 0, 'Sin errores JavaScript en las vistas probadas');
  console.log('RESULTADO: escritorio, tableta, móvil, temas, búsqueda, persistencia y confirmaciones aprobados.');
  console.log('Capturas: ' + output);
  ws.close();
})().catch(error => { console.error(error.message); process.exit(1); });
