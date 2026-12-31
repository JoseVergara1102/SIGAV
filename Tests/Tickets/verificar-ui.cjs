// Pruebas de navegador sin dependencias npm. Requiere Chromium con CDP y el host --servir.
const fs = require('node:fs');
const path = require('node:path');
const base = process.argv[2] || 'http://127.0.0.1:5200';
const cdp = process.argv[3] || 'http://127.0.0.1:9255';
const output = path.resolve(process.argv[4] || 'artifacts/tickets');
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
  const fixture=JSON.parse(fs.readFileSync(path.resolve('artifacts/tickets/visual.json'),'utf8'));
  await send('Page.enable');await send('Runtime.enable');await send('Network.clearBrowserCookies');await viewport(1440,1000);
  async function login(user,password){await go('/Cuenta/Login');await evaluate('document.querySelector("[name=usuario]").value='+JSON.stringify(user)+';document.querySelector("[name=pass]").value='+JSON.stringify(password)+';document.querySelector(".login-form-panel form").requestSubmit();true');await until('location.pathname==="/"&&document.readyState==="complete"');}
  await login('admin','123');await evaluate('localStorage.clear();true');
  await go('/Configuracion/Panel');check(await evaluate('document.querySelectorAll(".ops-config-link").length>=10'),'Centro de configuración con accesos operativos');await screenshot('configuracion-centro');
  await go('/Configuracion/MesaServicio');check(await evaluate('document.querySelectorAll(".ops-admin-sections>section").length===5&&!document.querySelector("fieldset").disabled'),'Configuración de áreas, servicios, agentes, prioridades y SLA');await screenshot('configuracion-mesa-servicio');
  await go('/Configuracion/AccesosTickets');
  check(await evaluate('document.querySelectorAll("[data-access-row]").length>=4'),'Matriz de roles incluye las áreas de atención');
  const targetRole=await evaluate('[...document.querySelector("#rolId").options].find(o=>o.textContent.includes('+JSON.stringify(fixture.usuario.replace(/solicitante$/,''))+'+"SIS"))?.value');
  await go('/Configuracion/AccesosTickets?rolId='+targetRole);
  check(await evaluate('!!document.querySelector("[data-ticket-access]")&&!document.querySelector("fieldset").disabled'),'Rol de prueba editable desde configuración');
  await evaluate('const r=document.querySelector("[data-access-row]");r.querySelector("[data-access-profile]").selectedIndex=1;r.dispatchEvent(new Event("change"));true');
  check(await evaluate('document.querySelector("[data-access-row] [data-access-flag=asignar]").disabled&&document.querySelector("[data-access-row] [data-access-flag=internos]").disabled'),'Solicitante oculta operaciones administrativas incompatibles');
  await evaluate('const r=document.querySelector("[data-access-row]");r.querySelector("[data-access-profile]").selectedIndex=4;r.dispatchEvent(new Event("change"));r.querySelector("[data-access-flag=asignar]").checked=true;r.dispatchEvent(new Event("change"));true');
  check(await evaluate('!document.querySelector("[data-access-row] [data-access-flag=transferir]").disabled'),'Transferencia depende de administración y asignación');
  await screenshot('accesos-tickets-rol');await viewport(390,844,true);
  check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Matriz de roles sin desbordamiento móvil');await screenshot('accesos-tickets-movil');
  await viewport(1440,1000);await evaluate('document.getElementById("themeToggle").click();true');await sleep(200);await screenshot('accesos-tickets-oscuro');await evaluate('document.getElementById("themeToggle").click();true');
  await go('/Configuracion/Parametros');check(await evaluate('!!document.querySelector("[name=SesionMinutos]")&&!!document.querySelector("[name=MaxArchivoMb]")'),'Parámetros de seguridad y adjuntos');await screenshot('configuracion-parametros');
  await go('/Tickets/Panel');check(await evaluate('!![...document.querySelectorAll(".module-option")].find(a=>a.dataset.module==="tk")'),'Módulo general de tickets en barra principal');check(await evaluate('document.querySelectorAll(".ops-kpis article").length===4'),'Panel de tickets con métricas reales');await screenshot('tickets-panel');
  await go('/Tickets/Bandeja');check(await evaluate('document.querySelectorAll("tbody tr").length>=4'),'Bandeja muestra casos por área');await screenshot('tickets-bandeja');
  await go('/Tickets/Casos/Detalle/'+fixture.ticket);check(await evaluate('document.querySelectorAll(".ops-message").length>=4'),'Conversación y trazabilidad del caso');await until('[...document.querySelectorAll(".ops-attachments img")].every(i=>i.complete&&i.naturalWidth>0)');check(true,'Imágenes autorizadas se visualizan correctamente');await screenshot('tickets-detalle');
  await go('/Tickets/Indicadores');check(await evaluate('document.querySelectorAll(".ops-bar").length>=4'),'Indicadores por área con datos reales');await screenshot('tickets-indicadores');
  await evaluate('document.querySelector("form[action*=Salir]").requestSubmit();true');await until('location.pathname==="/Cuenta/Login"&&document.readyState==="complete"');await login(fixture.usuario,'PruebaTickets123!');
  await go('/Tickets/Casos/Registrar');await evaluate('document.querySelector("[data-ticket-area]").value=[...document.querySelector("[data-ticket-area]").options].find(o=>o.textContent==="Sistemas").value;document.querySelector("[data-ticket-area]").dispatchEvent(new Event("change"));true');
  check(await evaluate('[...document.querySelector("[data-ticket-category]").options].filter(o=>o.value).every(o=>o.dataset.area===document.querySelector("[data-ticket-area]").value)'),'Formulario filtra categorías por área');await screenshot('tickets-radicacion');
  const png=path.join(output,'evidencia-prueba.png');fs.writeFileSync(png,Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=','base64'));
  const documentNode=await send('DOM.getDocument');const fileInput=await send('DOM.querySelector',{nodeId:documentNode.root.nodeId,selector:'input[type=file]'});await send('DOM.setFileInputFiles',{nodeId:fileInput.nodeId,files:[png]});
  const subject=fixture.usuario.replace(/solicitante$/,'')+' navegador';
  await evaluate('[...document.querySelectorAll("input")].find(i=>i.name==="Entrada.Titulo").value='+JSON.stringify(subject)+';[...document.querySelectorAll("textarea")].find(i=>i.name==="Entrada.Descripcion").value="Solicitud creada desde navegador con imagen";document.querySelector("[data-ticket-category]").value=[...document.querySelector("[data-ticket-category]").options].find(o=>o.value).value;[...document.querySelectorAll("select")].find(i=>i.name==="Entrada.PrioridadId").value=[...[...document.querySelectorAll("select")].find(i=>i.name==="Entrada.PrioridadId").options].find(o=>o.textContent==="Normal").value;document.querySelector("form[data-ticket-form]").requestSubmit();true');
  await until('location.pathname.startsWith("/Tickets/Casos/Detalle/")&&document.readyState==="complete"');check(true,'Funcionario radica caso con imagen desde formulario real');
  await until('document.querySelector(".ops-attachments img")?.naturalWidth>0');check(true,'Adjunto de radicación conservado y visualizado');
  await evaluate('document.getElementById("cuerpo").value="Respuesta escrita desde el navegador";document.getElementById("cuerpo").form.requestSubmit();true');await until('document.readyState==="complete"&&document.body.textContent.includes("Respuesta escrita desde el navegador")');check(true,'Respuesta escrita desde interfaz del funcionario');
  await viewport(390,844,true);await go('/Tickets/Panel');check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Portal de tickets sin desbordamiento móvil');await screenshot('tickets-movil');
  await viewport(1440,1000);await go('/Tickets/Panel');await evaluate('document.getElementById("themeToggle").click();true');await sleep(250);await screenshot('tickets-oscuro');
  check(errors.length===0,'Sin errores JavaScript en tickets y configuración');console.log('RESULTADO: revisión visual de ticketera aprobada.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});