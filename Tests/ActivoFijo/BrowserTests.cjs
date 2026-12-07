// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5198';
const cdp = process.argv[3] || 'http://127.0.0.1:9234';
const output = path.resolve(process.argv[4] || 'artifacts/activo-fijo');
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
  await go('/Cuenta/Login');
  await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
  await until('location.pathname==="/"&&document.readyState==="complete"');
  await go('/ActivoFijo/Panel');check(await evaluate('document.querySelectorAll(".af-grid .af-card").length===3'),'Activo fijo muestra las tres áreas');await screenshot('activo-fijo-areas');
  for(const name of ['Mantenimiento','Biomedica']){await go('/ActivoFijo/'+name);check(await evaluate('!!document.querySelector(".sistemas-dashboard")'),'Área separada: '+name);}
  await go('/ActivoFijo/Sistemas');check(await evaluate('!!document.querySelector(".systems-section")&&!!document.querySelector("#equiposAtencion")'),'Sistemas presenta prioridades y seguimiento operativo');check(await evaluate('document.querySelectorAll(".systems-kpi").length===5'),'Indicadores operativos visibles');await screenshot('sistemas-dashboard');
  const inventory=await evaluate('(async()=>{const r=await fetch("/ActivoFijo/EquiposBusqueda/Buscar?modulo=af.sistemas.inventario&q=AFTEST");return await r.json();})()');check(inventory.total>=3,'Inventario de prueba disponible para búsqueda');
  for(const route of ['/ActivoFijo/Mantenimientos/Registrar','/ActivoFijo/Incidencias/Registrar','/ActivoFijo/Bajas/Registrar','/ActivoFijo/Documentos','/ActivoFijo/Etiquetas']){await go(route);check(await evaluate('!!document.querySelector("[data-af-picker]")&&!document.querySelector("select[name=EquipoId]")'),'Equipo por modal: '+route);}
  await go('/ActivoFijo/Mantenimientos/Registrar');await evaluate('document.querySelector("[data-af-open]").click();true');await until('document.getElementById("afEquipoModal").classList.contains("show")');check(await evaluate('!document.querySelector("#afEquipoResultados button")'),'Modal de equipos inicia sin enumerar activos');
  await evaluate('const q=document.getElementById("afEquipoQ");q.value="AFTEST";q.dispatchEvent(new Event("input",{bubbles:true}));true');await until('document.querySelectorAll("#afEquipoResultados button").length>0');check(await evaluate('!document.getElementById("afEquipoNext").disabled'),'Resultados paginados a veinte equipos');await screenshot('sistemas-buscador-equipo');await evaluate('document.getElementById("afEquipoNext").click();true');await until('document.getElementById("afEquipoPagina").textContent==="Página 2"');await evaluate('document.querySelector("#afEquipoResultados button").click();true');await until('!document.getElementById("afEquipoModal").classList.contains("show")');check(await evaluate('Number(document.querySelector("[data-af-value]").value)>0'),'Elegir equipo completa el formulario');await evaluate('document.querySelector("[data-af-clear]").click();true');check(await evaluate('document.querySelector("[data-af-value]").value===""'),'Quitar equipo limpia el formulario');
  await go('/ActivoFijo/Equipos/Registrar');check(await evaluate('!!document.querySelector("[data-colaborador-picker]")&&!document.querySelector("select[name=ResponsableId]")'),'Custodio se busca mediante modal de colaboradores');await screenshot('sistemas-registro-equipo');
  for(const width of [1440,390]){await viewport(width,width===390?844:1000,width===390);for(const route of ['/ActivoFijo/Panel','/ActivoFijo/Sistemas','/ActivoFijo/Equipos','/ActivoFijo/Equipos/Registrar','/ActivoFijo/Importaciones','/ActivoFijo/Mantenimientos','/ActivoFijo/Incidencias']){await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento '+width+'px: '+route);}await go('/ActivoFijo/Sistemas');await screenshot('sistemas-dashboard-'+width);}
  await go('/ActivoFijo/Incidencias/Registrar');await evaluate('document.querySelector("[data-af-open]").click();true');await until('document.getElementById("afEquipoModal").classList.contains("show")');check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Modal de equipos adaptable a móvil');await screenshot('sistemas-modal-movil');await evaluate('document.querySelector("#afEquipoModal [data-bs-dismiss]").click();true');
  await viewport(1440,1000);await go('/ActivoFijo/Sistemas');await evaluate('document.documentElement.dataset.bsTheme="dark";true');await screenshot('sistemas-dashboard-oscuro');
  check(errors.length===0,'Sin errores JavaScript en los flujos revisados');console.log('RESULTADO: interfaz AF, escritorio, móvil y modales aprobados.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});
