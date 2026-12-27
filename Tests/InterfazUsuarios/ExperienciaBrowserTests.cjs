// Ejecutar contra el host local de NavegacionTests --servir y Chromium con CDP.
// Usa la sesión ya abierta por DashboardsBrowserTests; no modifica registros.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5195';
const cdp = process.argv[3] || 'http://127.0.0.1:9232';
const output = path.resolve(process.argv[4] || 'artifacts/experiencia-institucional');
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
  fs.mkdirSync(output, { recursive: true });
  const pages = await (await fetch(cdp + '/json/list')).json();
  const ws = new WebSocket(pages.find(page => page.type === 'page').webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  let next = 0;
  const pending = new Map(), errors = [];
  ws.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.id) { const task = pending.get(message.id); pending.delete(message.id); message.error ? task.reject(new Error(message.error.message)) : task.resolve(message.result); }
    if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); ws.send(JSON.stringify({ id, method, params })); });
  const evaluate = async expression => {
    const result = await send('Runtime.evaluate', { expression: '{' + expression + '}', returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const check = (condition, message) => { if (!condition) throw new Error(message); console.log('OK: ' + message); };
  async function go(route) {
    await send('Page.navigate', { url: base + route });
    for (let n = 0; n < 150; n++) {
      if (await evaluate('location.pathname===' + JSON.stringify(new URL(route, base).pathname) + '&&document.readyState==="complete"')) { await sleep(150); return; }
      await sleep(100);
    }
    throw new Error('No se pudo abrir ' + route);
  }
  async function screenshot(name) {
    await evaluate('window.scrollTo(0,0);true'); await sleep(150);
    const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
    fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
  }
  const type = text => evaluate('const input=document.getElementById("processSearch");input.value=' + JSON.stringify(text) + ';input.dispatchEvent(new Event("input",{bubbles:true}));true');
  await send('Page.enable'); await send('Runtime.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });
  await go('/');
  await evaluate('if(document.documentElement.dataset.presentation==="true")document.querySelector("[data-presentation-toggle]").click();true');
  check(await evaluate('!!document.querySelector("[data-process-explorer]")'), 'Inicio con explorador de procesos');
  const total = await evaluate('document.querySelectorAll("[data-process-link]").length');
  check(total > 0, 'Procesos reales disponibles para la sesión');
  check(await evaluate('[...document.querySelectorAll(".module-rail-scroll .rail-link")].every(link=>{const label=link.querySelector(".rail-module-label");return label&&label.getBoundingClientRect().height>0&&getComputedStyle(label).display!=="none";})'), 'Áreas identificadas con nombres visibles en la navegación');
  check(await evaluate('const allowed=[...document.getElementById("navDirectory").content.querySelectorAll("a")].map(a=>new URL(a.getAttribute("href"),location.href).pathname);[...document.querySelectorAll("[data-process-link]")].every(a=>allowed.includes(a.pathname))'), 'Explorador limitado a accesos autorizados del directorio');
  await type('sin_coincidencias_987654');
  check(await evaluate('!document.querySelector("[data-process-empty]").hidden&&[...document.querySelectorAll("[data-process-module]")].every(c=>c.hidden)'), 'Búsqueda vacía comunica el resultado');
  await evaluate('document.querySelector("[data-process-reset]").click();true');
  check(await evaluate('document.activeElement.id==="processSearch"&&[...document.querySelectorAll("[data-process-link]")].every(a=>!a.hidden)'), 'Restablecer devuelve todos los procesos y el foco');
  await type('GESTIÓN');
  const accented = await evaluate('[...document.querySelectorAll("[data-process-link]")].filter(a=>!a.hidden).map(a=>a.href).join("|")');
  await type('gestion');
  check(accented === await evaluate('[...document.querySelectorAll("[data-process-link]")].filter(a=>!a.hidden).map(a=>a.href).join("|")'), 'Búsqueda equivalente con tildes y mayúsculas');
  await type('');
  await evaluate('document.querySelector("[data-process-favorites]").click();true');
  check(await evaluate('[...document.querySelectorAll("[data-process-link]")].filter(a=>!a.hidden).every(a=>a.dataset.favorite==="true")'), 'Filtro de favoritos muestra únicamente favoritos');
  await evaluate('document.querySelector("[data-process-reset]").click();true');
  check(await evaluate('[...document.querySelectorAll(".experience-process-list")].every(d=>!d.open)'), 'Detalles recuperan su estado al limpiar filtros');
  await evaluate('document.querySelector("[data-priority-filter=pending]").click();true');
  check(await evaluate('[...document.querySelectorAll("[data-priority-card]")].filter(c=>!c.hidden).every(c=>c.dataset.pending==="true")'), 'Seguimiento filtra los indicadores con pendientes');
  await evaluate('document.querySelector("[data-priority-filter=all]").click();true');
  check(await evaluate('[...document.querySelectorAll("[data-priority-card]")].every(c=>!c.hidden)'), 'Seguimiento permite recuperar todos los indicadores');
  await screenshot('panel-principal');
  await evaluate('document.querySelector("[data-presentation-toggle]").click();true');
  await sleep(250);
  check(await evaluate('getComputedStyle(document.getElementById("sidebar")).display==="none"&&getComputedStyle(document.querySelector(".app-workspace")).marginLeft==="0px"&&!document.querySelector(".experience-presentation-bar").hidden'), 'Presentación amplía el contenido y ofrece salida visible');
  await go('/Home/Dashboard');
  check(await evaluate('document.documentElement.dataset.presentation==="true"'), 'Presentación se conserva al cambiar de vista');
  await screenshot('indicadores-presentacion');
  await send('Input.dispatchKeyEvent', { type: 'keyDown', key: 'Escape', code: 'Escape', windowsVirtualKeyCode: 27 });
  check(await evaluate('document.documentElement.dataset.presentation==="false"&&document.activeElement.hasAttribute("data-presentation-toggle")'), 'Escape restaura navegación y foco');
  await evaluate('document.querySelector(".experience-search").click();true');
  check(await evaluate('document.getElementById("navCommand").open'), 'Búsqueda global desde la barra superior');
  await evaluate('document.getElementById("navCommand").close();true');
  await go('/Guia');
  check(await evaluate('document.querySelectorAll(".experience-guide-card").length>0&&document.querySelectorAll(".experience-guide-card details").length===document.querySelectorAll(".experience-guide-card").length'), 'Guía agrupada con pasos desplegables por proceso');
  await evaluate('document.querySelector(".experience-guide-card summary").click();true');
  check(await evaluate('document.querySelector(".experience-guide-card details").open'), 'Ruta de trabajo se despliega');
  await screenshot('guia-procesos');
  await go('/Guia?q=sin_coincidencias_987654');
  check(await evaluate('document.querySelectorAll(".experience-guide-card").length===0&&!!document.querySelector(".experience-no-results")'), 'Guía informa búsquedas sin resultados');
  for (const route of ['/', '/Home/Dashboard', '/Guia', '/TalentoHumano/Panel']) {
    await go(route);
    for (const width of [1440, 390, 320]) {
      await send('Emulation.setDeviceMetricsOverride', { width, height: 900, deviceScaleFactor: 1, mobile: width < 600 });
      await sleep(100);
      check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'), `Sin desbordamiento a ${width}px: ${route}`);
    }
    await evaluate('if(document.documentElement.dataset.bsTheme!=="dark")document.getElementById("themeToggle").click();true');
    check(await evaluate('document.documentElement.dataset.bsTheme==="dark"'), 'Tema oscuro: ' + route);
    await screenshot('movil-oscuro-' + (route.split('/').filter(Boolean).join('-') || 'inicio'));
    await evaluate('document.getElementById("themeToggle").click();true');
    await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });
  }
  check(errors.length === 0, 'Sin errores JavaScript durante la prueba');
  await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await go('/');
  check(await evaluate('getComputedStyle(document.querySelector(".experience-module")).animationName==="none"'), 'Respeta la preferencia de movimiento reducido');
  await send('Emulation.setEmulatedMedia', { features: [] });
  console.log('RESULTADO: exploración, prioridades, presentación, ayuda y adaptación verificados.');
  ws.close();
})().catch(error => { console.error(error); process.exit(1); });
