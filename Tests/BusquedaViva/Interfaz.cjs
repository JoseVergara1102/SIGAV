const fs = require('node:fs'), path = require('node:path');
const base = 'http://127.0.0.1:5215', cdp = process.argv[2] || 'http://127.0.0.1:9236';
const output = path.resolve('artifacts/busqueda-viva');
const session = JSON.parse(fs.readFileSync(path.join(output, 'sesion.json'), 'utf8'));
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
  const pages = await (await fetch(cdp + '/json/list')).json();
  const socket = new WebSocket(pages.find(p => p.type === 'page').webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  let next = 0; const pending = new Map(), errors = [], requests = [];
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.id) { const task = pending.get(message.id); pending.delete(message.id); message.error ? task.reject(new Error(message.error.message)) : task.resolve(message.result); }
    if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.exception?.description || message.params.exceptionDetails.text);
    if (message.method === 'Network.requestWillBeSent') requests.push({ url: message.params.request.url, method: message.params.request.method, type: message.params.type });
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
  const evaluate = async expression => { const result = await send('Runtime.evaluate', { expression: '(async()=>{' + expression + '})()', returnByValue: true, awaitPromise: true }); if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text); return result.result.value; };
  const check = (value, text) => { if (!value) throw new Error(text); console.log('OK: ' + text); };
  async function until(expression, timeout = 16000) { const started = Date.now(); while (Date.now() - started < timeout) { if (await evaluate(expression)) return; await sleep(100); } throw new Error('La interfaz no completó la consulta: ' + expression.slice(0, 100)); }
  async function go(route) { await send('Page.navigate', { url: base + route }); await until(`return location.pathname===${JSON.stringify(route.split('?')[0])} && document.readyState==='complete' && !!document.querySelector('script[src*="busqueda-en-vivo"]');`); }
  async function type(value, name = 'q') {
    await evaluate(`const i=document.querySelector('#mainContent form[method="get"] [name=${JSON.stringify(name)}]');if(!i)throw Error('Campo de búsqueda ausente');i.focus();i.value=${JSON.stringify(value)};if(i.type!=='number')i.setSelectionRange(i.value.length,i.value.length);i.dispatchEvent(new Event('input',{bubbles:true}));`);
  }
  await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 1500, height: 950, deviceScaleFactor: 1, mobile: false });
  const separator = session.Cookie.indexOf('='); await send('Network.setCookie', { name: session.Cookie.slice(0, separator), value: session.Cookie.slice(separator + 1), url: base, httpOnly: true });
  await go('/Nomina/Empleados');
  const documentId = await evaluate(`const html=await(await fetch('/Nomina/Empleados?pagina=2')).text();const doc=new DOMParser().parseFromString(html,'text/html');return doc.querySelector('.nm-table tbody tr td:nth-child(2)').textContent.trim().split(' ').filter(Boolean).slice(1).join(' ');`);
  await evaluate("window.__originalDocument=document;window.__keptForm=document.querySelector('#mainContent form[method=get]');window.__updates=0;document.addEventListener('sigav:content-updated',()=>window.__updates++);");
  await type(documentId); await until(`return new URL(location.href).searchParams.get('q')===${JSON.stringify(documentId)} && !document.querySelector('#mainContent[aria-busy=true]');`);
  check(await evaluate(`return document.querySelector('.nm-table tbody').textContent.includes(${JSON.stringify(documentId)}) && document===window.__originalDocument && window.__keptForm===document.querySelector('#mainContent form[method=get]');`), 'Busca en la base completa y encuentra colaboradores que estaban en otra página');
  check(await evaluate("return document.activeElement.name==='q' && document.activeElement.selectionStart===document.activeElement.value.length;"), 'Conserva el foco y el cursor mientras llegan los resultados');
  const before = requests.length;
  for (const term of ['Z', 'ZZ', 'ZZZ', 'ZZZ_SIN_COINCIDENCIAS']) { await type(term); await sleep(35); }
  await until("return new URL(location.href).searchParams.get('q')==='ZZZ_SIN_COINCIDENCIAS' && !document.querySelector('#mainContent[aria-busy=true]');");
  check(requests.slice(before).filter(r=>r.type==='Fetch'&&r.url.includes('/Nomina/Empleados')).length===1, 'Agrupa una ráfaga de escritura en una sola consulta');
  check(await evaluate("return document.querySelector('.nm-table tbody').rows.length===0;"), 'Muestra resultados vacíos sin exigir Enter');
  await type(''); await until("return new URL(location.href).searchParams.get('q')==='' && document.querySelector('.nm-table tbody').rows.length>0;");
  await evaluate("const s=document.querySelector('select[name=estado]');s.value='inactivo';s.dispatchEvent(new Event('change',{bubbles:true}));");
  await until("return new URL(location.href).searchParams.get('estado')==='inactivo' && !document.querySelector('#mainContent[aria-busy=true]');");
  await type('ZZZ_ESTADO'); await until("return new URL(location.href).searchParams.get('q')==='ZZZ_ESTADO' && !document.querySelector('#mainContent[aria-busy=true]');");
  check(await evaluate("return new URL(location.href).searchParams.get('estado')==='inactivo';"), 'Mantiene los filtros de estado al escribir');
  await go('/Nomina/Empleados?pagina=2'); await type(documentId); await until(`return new URL(location.href).searchParams.get('q')===${JSON.stringify(documentId)} && !document.querySelector('#mainContent[aria-busy=true]');`);
  check(await evaluate("return !new URL(location.href).searchParams.has('pagina') || new URL(location.href).searchParams.get('pagina')==='1';"), 'Vuelve a la primera página al cambiar los criterios');
  await evaluate("window.__nativeFetch=window.fetch;window.fetch=async(...args)=>{const r=await window.__nativeFetch(...args);if(String(args[0]).includes('ZZZ_ANTERIOR')){window.__oldReady=true;await new Promise(resolve=>setTimeout(resolve,1700));}return r;};");
  await type('ZZZ_ANTERIOR'); await until('return window.__oldReady===true;'); await type(documentId); await until(`return new URL(location.href).searchParams.get('q')===${JSON.stringify(documentId)} && !document.querySelector('#mainContent[aria-busy=true]');`); await sleep(1800);
  check(await evaluate(`return new URL(location.href).searchParams.get('q')===${JSON.stringify(documentId)} && document.querySelector('.nm-table tbody').textContent.includes(${JSON.stringify(documentId)});`), 'Una respuesta anterior retrasada no reemplaza la búsqueda más reciente');
  await evaluate("window.fetch=(...args)=>String(args[0]).includes('ZZZ_ERROR')?Promise.reject(new TypeError('Fallo simulado')):window.__nativeFetch(...args);"); await type('ZZZ_ERROR');
  await until("return !!document.querySelector('[data-live-search-status].live-search-error');");
  check(await evaluate("return document.querySelector('.nm-table tbody').rows.length>0;"), 'Conserva los resultados anteriores si falla la conexión');
  await evaluate('window.fetch=window.__nativeFetch;'); await type(''); await until("return new URL(location.href).searchParams.get('q')==='' && !document.querySelector('#mainContent[aria-busy=true]');");
  await go('/TalentoHumano/Contratos');
  const contractEmployee = await evaluate("return document.querySelector('.table tbody tr td:nth-child(2)').textContent.trim();");
  await evaluate("document.querySelector('[data-colaborador-abrir]').click();");
  await until("return document.querySelector('#buscarColaboradorModal').classList.contains('show');");
  await evaluate(`const i=document.getElementById('buscarColaboradorTexto');i.value=${JSON.stringify(contractEmployee)};i.dispatchEvent(new Event('input',{bubbles:true}));`);
  await until("return document.querySelectorAll('#buscarColaboradorResultados [data-elegir-id]').length>0;");
  await evaluate("document.querySelector('#buscarColaboradorResultados [data-elegir-id]').click();");
  await until("return new URL(location.href).searchParams.get('empleadoId') && !document.querySelector('#mainContent[aria-busy=true]');");
  check(await evaluate(`const rows=[...document.querySelectorAll('.table tbody tr')];return rows.length>0 && rows.every(row=>row.cells[1].textContent.trim()===${JSON.stringify(contractEmployee)});`), 'El buscador de colaboradores filtra los contratos al elegir una coincidencia');
  await go('/Nomina/Liquidaciones');
  await evaluate("const i=document.querySelector('input[name=mes]');i.value='2027-01';i.dispatchEvent(new Event('change',{bubbles:true}));");
  await until("return new URL(location.href).searchParams.get('mes')==='2027-01' && !document.querySelector('#mainContent[aria-busy=true]');");
  check(await evaluate("return document.querySelector('.nm-pay-hero')!==null;"), 'Los filtros de fecha también actualizan la consulta automáticamente');
  const searches = [
    ['/Nomina/Contratos','q'],['/Nomina/Conceptos','q'],['/Nomina/Talento','q'],
    ['/TalentoHumano/Empleados','q'],['/TalentoHumano/Salarios','q'],
    ['/Configuracion/Usuarios','q'],['/Configuracion/Auditoria','usuario'],
    ['/ActivoFijo/Equipos','Q'],['/ActivoFijo/Documentacion','Q'],
    ['/Calidad/Documentacion','buscar'],['/Tickets/Casos','buscar'],['/Guia','q']
  ];
  for (const [route, field] of searches) {
    await go(route); await type('ZZZ_PRUEBA_BUSQUEDA', field);
    await until(`return new URL(location.href).searchParams.get(${JSON.stringify(field)})==='ZZZ_PRUEBA_BUSQUEDA' && !document.querySelector('#mainContent[aria-busy=true]');`);
    check(await evaluate(`return document.activeElement.name===${JSON.stringify(field)};`), 'Búsqueda en vivo en '+route);
    if(route==='/Calidad/Documentacion')check(await evaluate("return [...document.querySelectorAll('#mainContent form[method=get] a[href*=Imprimir]')].every(a=>a.href.includes('ZZZ_PRUEBA_BUSQUEDA'));"), 'Los enlaces de PDF e impresión conservan la búsqueda actualizada');
  }
  await go('/Nomina/Contratos/Registrar'); const postsBefore = requests.filter(r=>r.method==='POST').length;
  await evaluate("const i=document.querySelector('[name=Numero]');i.value='TEXTO_SIN_GUARDAR';i.dispatchEvent(new Event('input',{bubbles:true}));"); await sleep(650);
  check(requests.filter(r=>r.method==='POST').length===postsBefore, 'Escribir en un formulario de registro no guarda ni envía operaciones');
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
  await go('/Nomina/Empleados'); await type(documentId); await until(`return new URL(location.href).searchParams.get('q')===${JSON.stringify(documentId)} && !document.querySelector('#mainContent[aria-busy=true]');`);
  check(await evaluate("return document.activeElement.name==='q' && document.documentElement.scrollWidth<=innerWidth+2;"), 'La búsqueda mantiene el teclado y el diseño en móvil');
  check(errors.length===0, 'Sin errores de JavaScript tras las actualizaciones');
  check(requests.every(r=>r.method!=='POST'), 'La prueba solo consultó información; no ejecutó cambios');
  socket.close();fs.writeFileSync(path.join(output,'detener'),'terminar');console.log('RESULTADO: búsqueda global, filtros, paginación, concurrencia, recuperación y móvil aprobados.');
})().catch(error=>{console.error(error.message);process.exit(1);});
