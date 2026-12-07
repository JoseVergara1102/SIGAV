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
  await send('Page.enable');await send('Runtime.enable');await send('Network.clearBrowserCookies');await viewport(1440,1000);
  await go('/Cuenta/Login');
  await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
  await until('location.pathname==="/"&&document.readyState==="complete"');
  for(const route of ['/TalentoHumano/Contratos/Registrar','/TalentoHumano/Documentos/Cargar','/TalentoHumano/Novedades/Registrar','/TalentoHumano/Vacaciones/Registrar','/TalentoHumano/Prestamos/Registrar','/TalentoHumano/Turnos/Registrar','/TalentoHumano/Vencimientos/RegistrarCurso','/TalentoHumano/Certificados/Registrar']){
    await go(route);
    check(await evaluate('!!document.querySelector("[data-colaborador-picker]")&&!document.querySelector("select[name=EmpleadoId],select[name=empleadoId]")'),'Buscador modal sin lista precargada: '+route);
  }
  await go('/TalentoHumano/Contratos/Registrar');
  await evaluate('document.querySelector("[data-colaborador-abrir]").click();true');await until('document.getElementById("buscarColaboradorModal").classList.contains("show")');
  check(await evaluate('document.getElementById("buscarColaboradorResultados").children.length===0'),'Modal no enumera colaboradores al abrir');
  await evaluate('const q=document.getElementById("buscarColaboradorTexto");q.value="JO";q.dispatchEvent(new Event("input",{bubbles:true}));true');
  await until('document.querySelectorAll("[data-elegir-id]").length>0');
  await screenshot('busqueda-colaborador-modal');
  await evaluate('window.elegido=document.querySelector("[data-elegir-id]").dataset.elegirId;document.querySelector("[data-elegir-id]").click();true');
  await until('!document.getElementById("buscarColaboradorModal").classList.contains("show")');
  check(await evaluate('document.getElementById("EmpleadoId").value===window.elegido&&!!document.querySelector(".colaborador-elegido")'),'Elegir en modal completa el identificador del formulario');
  await evaluate('document.querySelector("[data-colaborador-quitar]").click();true');
  check(await evaluate('document.getElementById("EmpleadoId").value===""'),'Se puede quitar el colaborador elegido');
  await viewport(390,844,true);await evaluate('document.querySelector("[data-colaborador-abrir]").click();true');
  await until('document.getElementById("buscarColaboradorModal").classList.contains("show")');
  check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Modal adaptable a móvil');await screenshot('busqueda-colaborador-movil');
  await evaluate('document.querySelector("#buscarColaboradorModal [data-bs-dismiss]").click();true');await viewport(1440,1000);
  await go('/TalentoHumano/Empleados');
  check(await evaluate('!!document.querySelector("a[href*=Plantilla]")&&!!document.querySelector("a[href*=Importar]")'),'Colaboradores ofrece descargar y cargar plantilla');
  await go('/TalentoHumano/Empleados/Importar');
  check(await evaluate('document.getElementById("archivo").accept===".xlsx"&&document.getElementById("archivo").form.enctype==="multipart/form-data"'),'Carga de plantilla Excel habilitada');await screenshot('carga-masiva-colaboradores');
  await go('/');
  const fixture=await evaluate('(async()=>{const titulo="Prueba modal UI "+Date.now();const token=document.querySelector("input[name=__RequestVerificationToken]").value;const fecha=new Date().toISOString().slice(0,10);const r=await fetch("/TalentoHumano/Evaluaciones/Registrar",{method:"POST",body:new URLSearchParams({Titulo:titulo,Tipo:"ClimaLaboral",Inicio:fecha,Fin:fecha,Preguntas:"Pregunta prueba",__RequestVerificationToken:token})});return {titulo,url:r.url,id:Number(r.url.split("/").pop())};})()');
  fs.writeFileSync(path.join(output,'fixture.json'),JSON.stringify(fixture));
  await go(new URL(fixture.url).pathname);
  check(await evaluate('document.querySelector("[data-campo=empleados]").dataset.multiple==="true"&&!document.querySelector("select[name=empleados]")'),'Asignación múltiple usa buscador modal');
  await evaluate('document.querySelector("[data-campo=empleados] [data-colaborador-abrir]").click();true');
  await until('document.getElementById("buscarColaboradorModal").classList.contains("show")');
  await evaluate('const q=document.getElementById("buscarColaboradorTexto");q.value="JO";q.dispatchEvent(new Event("input",{bubbles:true}));true');
  await until('document.querySelectorAll("[data-elegir-id]").length>0');
  await evaluate('document.querySelector("[data-elegir-id]").click();true');
  check(await evaluate('document.getElementById("buscarColaboradorModal").classList.contains("show")&&document.querySelectorAll("[data-campo=empleados] input[name=empleados]").length===1'),'Selección múltiple agrega sin cerrar el modal');
  check(await evaluate('document.querySelector("[data-elegir-id]").disabled'),'El modal evita duplicar una persona elegida');
  check(errors.length===0,'Sin errores JavaScript en buscador y plantilla');
  console.log('RESULTADO: búsqueda modal individual, múltiple, adaptación móvil y accesos de importación aprobados.');ws.close();
})().catch(error=>{console.error(error.message);process.exit(1);});