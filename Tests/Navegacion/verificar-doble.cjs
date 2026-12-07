// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5155';
const cdp = process.argv[3] || 'http://127.0.0.1:9235';
const output = path.resolve(process.argv[4] || 'artifacts/sidebar');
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
    for (let n = 0; n < 100; n++) { try { if (await evaluate(expression)) return; } catch { /* El documento puede estar cargando. */ } await sleep(100); }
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
  await evaluate('localStorage.clear();sessionStorage.clear();true');await go('/');
  check(await evaluate('Math.round(document.querySelector(".module-rail").getBoundingClientRect().width)===68'),'Barra principal de 68px');
  check(await evaluate('Math.round(document.getElementById("sidebarPanel").getBoundingClientRect().width)===252'),'Panel secundario de 252px');
  check(await evaluate('document.querySelectorAll(".module-rail-scroll .rail-link").length>=5'),'Módulos principales desde catálogo');
  const modules=[['inicio','/','Inicio'],['cfg','/Configuracion/Usuarios','Configuración'],['th','/TalentoHumano/Panel','Talento humano'],['cal','/Calidad/Panel','Calidad'],['af','/ActivoFijo/Sistemas','Activo fijo']];
  for(const [code,url,name] of modules){await go(url);check(await evaluate('document.getElementById("sidebar").dataset.module==='+JSON.stringify(code)),'Módulo seleccionado automáticamente: '+name);check(await evaluate('[...document.querySelectorAll("#institutionalMenu .nav-node")].every(n=>n.dataset.code.startsWith('+JSON.stringify(code+'.')+'))'),'Panel exclusivo de '+name);await screenshot('menu-'+code);}
  await go('/Calidad/Panel');await evaluate('document.getElementById("moduleSearch").value="acreditacion";document.getElementById("moduleSearch").dispatchEvent(new Event("input"));true');check(await evaluate('[...document.querySelectorAll("#institutionalMenu a")].some(a=>a.textContent.includes("Acreditación")&&a.getClientRects().length)'),'Buscar abre categorías y omite tildes');
  await evaluate('document.getElementById("moduleSearch").value="zzzxsinresultado";document.getElementById("moduleSearch").dispatchEvent(new Event("input"));true');check(await evaluate('!document.getElementById("noModules").hidden'),'Estado vacío en búsqueda local');
  await go('/Calidad/Riesgos');check(await evaluate('!!document.querySelector("#institutionalMenu [aria-current=page]")&&[...document.querySelectorAll(".nav-group.has-current")].every(g=>g.open)'),'Página y categorías activas identificadas');
  await evaluate('document.querySelector(".sidebar-collapse-all").click();true');check(await evaluate('[...document.querySelectorAll(".nav-group.has-current")].every(g=>g.open)'),'Contraer conserva abierta la categoría actual');
  await go('/Calidad/Pqrsf');await go('/Calidad/Panel');await evaluate('document.querySelector("[data-nav-tab=recent]").click();true');check(await evaluate('!document.getElementById("navPaneRecent").hidden&&document.getElementById("navRecentLinks").textContent.includes("PQRSF")'),'Recientes del módulo seleccionado');
  check(await evaluate('[...document.querySelectorAll("#navRecentLinks a")].every(a=>a.pathname.startsWith("/Calidad"))'),'Recientes excluyen otros módulos');
  await go('/Calidad/Panel');check(await evaluate('document.querySelector("[data-nav-tab=recent]").getAttribute("aria-selected")==="true"'),'Pestaña recordada al navegar');await evaluate('document.querySelector("[data-nav-tab=functions]").click();true');
  const favoriteBefore=await evaluate('[...document.getElementById("navDirectory").content.querySelectorAll("a")].find(a=>a.dataset.code==="cal.pamec").dataset.favorite');
  await evaluate('[...document.querySelectorAll(".nav-node")].find(n=>n.dataset.code==="cal.pamec").querySelector("form").requestSubmit();true');await until('[...document.getElementById("navDirectory").content.querySelectorAll("a")].find(a=>a.dataset.code==="cal.pamec").dataset.favorite!=='+JSON.stringify(favoriteBefore));check(true,'Favoritos guardados en SQL Server');
  await evaluate('[...document.querySelectorAll(".nav-node")].find(n=>n.dataset.code==="cal.pamec").querySelector("form").requestSubmit();true');await until('[...document.getElementById("navDirectory").content.querySelectorAll("a")].find(a=>a.dataset.code==="cal.pamec").dataset.favorite==='+JSON.stringify(favoriteBefore));check(true,'Favoritos restaurados después de prueba');
  await evaluate('document.getElementById("sidebarToggle").click();true');await sleep(250);check(await evaluate('Math.round(document.getElementById("sidebar").getBoundingClientRect().width)===68&&document.getElementById("sidebarPanel").inert'),'Contraer conserva barra y retira foco del panel');await screenshot('menu-contraido');await go('/Calidad/Panel');check(await evaluate('document.documentElement.dataset.sidebar==="collapsed"'),'Contracción persiste entre páginas');
  await send('Input.dispatchKeyEvent',{type:'keyDown',key:'k',code:'KeyK',modifiers:2,windowsVirtualKeyCode:75});await send('Input.dispatchKeyEvent',{type:'keyUp',key:'k',code:'KeyK',modifiers:2,windowsVirtualKeyCode:75});check(await evaluate('document.getElementById("navCommand").open&&document.activeElement.id==="navCommandInput"'),'Ctrl+K funciona con panel contraído');
  await evaluate('document.getElementById("navCommandInput").value="cargos";document.getElementById("navCommandInput").dispatchEvent(new Event("input"));true');check(await evaluate('document.querySelectorAll("#navCommandResults a").length>0'),'Buscador global descubre funciones de otros módulos');await screenshot('buscador-global');await evaluate('document.querySelector("[data-command-close]").click();document.getElementById("sidebarToggle").click();true');
  await viewport(1024,768);await go('/TalentoHumano/Empleados');check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento a 1024px');await screenshot('menu-tableta-escritorio');
  await viewport(768,1024,true);await go('/Calidad/Panel');await evaluate('document.getElementById("sidebarToggle").focus();document.getElementById("sidebarToggle").click();true');await sleep(250);check(await evaluate('document.body.classList.contains("sidebar-open")&&document.querySelector(".app-workspace").inert'),'Tableta abre navegación superpuesta y protege foco');await screenshot('menu-tableta');await evaluate('document.querySelector(".sidebar-close").click();true');
  await viewport(390,844,true);await go('/Calidad/Panel');check(await evaluate('document.getElementById("sidebar").inert&&document.documentElement.scrollWidth<=innerWidth+1'),'Menú móvil cerrado sin controles enfocables ni desbordamiento');await evaluate('document.getElementById("sidebarToggle").focus();document.getElementById("sidebarToggle").click();true');await sleep(250);await screenshot('menu-movil');
  await evaluate('document.querySelector(".module-rail-tools [data-command-open]").click();true');check(await evaluate('document.getElementById("navCommand").open'),'Buscador global funciona dentro del menú móvil');await screenshot('buscador-movil');
  await send('Input.dispatchKeyEvent',{type:'keyDown',key:'Escape',code:'Escape',windowsVirtualKeyCode:27});await send('Input.dispatchKeyEvent',{type:'keyUp',key:'Escape',code:'Escape',windowsVirtualKeyCode:27});check(await evaluate('!document.getElementById("navCommand").open&&document.body.classList.contains("sidebar-open")'),'Escape cierra buscador y conserva menú móvil');
  await evaluate('document.querySelector(".sidebar-close").click();true');check(await evaluate('!document.querySelector(".app-workspace").inert&&document.activeElement.id==="sidebarToggle"'),'Cerrar móvil restaura foco y contenido');
  await viewport(1440,1000);await go('/ActivoFijo/Sistemas');await evaluate('document.getElementById("themeToggle").click();true');await sleep(250);await screenshot('menu-oscuro');check(await evaluate('getComputedStyle(document.getElementById("sidebarPanel")).backgroundColor!=="rgb(255, 255, 255)"'),'Tema oscuro aplicado al panel secundario');
  check(errors.length===0,'Sin excepciones JavaScript');console.log('RESULTADO: doble navegación transversal verificada.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});