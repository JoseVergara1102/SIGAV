// Navegador local mediante CDP; no instala paquetes ni modifica datos. Las capturas ocultan los datos personales.
const fs = require('node:fs'), path = require('node:path');
const cdp = 'http://127.0.0.1:' + process.argv[2], base = process.argv[3], output = path.resolve('artifacts/ficha-rapida');
fs.mkdirSync(output, { recursive: true });
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
// Cada listado se recorre en su propia pestaña, en paralelo.
async function recorrer(name, route) {
  const page = await (await fetch(cdp + '/json/new?about:blank', { method: 'PUT' })).json();
  const socket = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  let next = 0, failures = 0; const pending = new Map(), errors = [];
  socket.onmessage = ({ data }) => {
    const m = JSON.parse(data);
    if (m.id) { const t = pending.get(m.id); pending.delete(m.id); m.error ? t.reject(new Error(m.error.message)) : t.resolve(m.result); }
    if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
  const ev = async expression => { const r = await send('Runtime.evaluate', { expression: '(async()=>{' + expression + '})()', returnByValue: true, awaitPromise: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description); return r.result.value; };
  const check = (ok, text) => { if (!ok) failures++; console.log((ok ? 'OK: ' : 'FALLA: ') + text); };
  const until = async (expression, ms = 12000) => { for (let t = 0; t < ms; t += 100) { try { if (await ev(expression)) return true; } catch { } await sleep(100); } return false; };
  const key = async (name, code) => { for (const type of ['keyDown', 'keyUp']) await send('Input.dispatchKeyEvent', { type, key: name, code: name, windowsVirtualKeyCode: code, ...(name === 'Enter' && type === 'keyDown' ? { text: '\r' } : {}) }); };
  const abierta = "const m=document.getElementById('fichaRapidaModal');return m.classList.contains('show')&&!m.hasAttribute('aria-busy')&&m.querySelectorAll('.ficha-grupo').length>1;";
  const cerrada = "const m=document.getElementById('fichaRapidaModal');return !m.classList.contains('show')&&getComputedStyle(m).display==='none'&&!document.querySelector('.modal-backdrop');";
  const clic = async selector => { const p = await ev(`const e=document.querySelector(${JSON.stringify(selector)});if(!e)return null;e.scrollIntoView({block:'center',behavior:'instant'});await new Promise(r=>setTimeout(r,350));const r=e.getClientRects()[0],x=r.x+Math.min(r.width/2,30),y=r.y+r.height/2;return {x,y,libre:!!document.elementFromPoint(x,y)?.closest(${JSON.stringify(selector)})};`); if (!p?.libre) { check(false, 'Nada tapa ' + selector); return false; } for (const type of ['mousePressed', 'mouseReleased']) await send('Input.dispatchMouseEvent', { type, x: p.x, y: p.y, button: 'left', clickCount: 1 }); return true; };
  await send('Emulation.setFocusEmulationEnabled', { enabled: true }); await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
  for (const c of process.env.SIGAV_COOKIES.split('\n')) { const i = c.indexOf('='); await send('Network.setCookie', { name: c.slice(0, i), value: c.slice(i + 1), url: base, httpOnly: true }); }
  const go = async route => { await ev('window.paginaAnterior=true;'); await send('Page.navigate', { url: base + route }); if (!await until(`return !window.paginaAnterior&&location.pathname===${JSON.stringify(route)}&&document.readyState==='complete'&&!!document.querySelector('main [data-ficha]');`)) throw new Error('No cargó ' + route); await ev("document.querySelectorAll('.modal.show [data-bs-dismiss]').forEach(b=>b.click());"); await sleep(500); };
  const foto = async name => { await ev("document.querySelectorAll('#fichaRapidaModal dd,#fichaRapidaModal h2,.ficha-subtitulo').forEach(d=>d.childNodes.forEach(n=>{if(n.nodeType===3)n.textContent=n.textContent.replace(/[\\p{L}]/gu,'x').replace(/\\d/g,'0')}));document.querySelector('main').style.filter='blur(6px)';"); await sleep(350); const r = await send('Page.captureScreenshot', { format: 'png' }); fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(r.data, 'base64')); };
  for (const [medio, w, h] of [['escritorio', 1440, 900], ['móvil', 390, 844]]) {
    await send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: w < 500 });
    {
      await go(route); await clic('main [data-ficha]');
      check(await until(abierta), `${medio}: el clic abre el resumen del ${name}`); await sleep(400);
      check(await until("const c=document.querySelector('#fichaRapidaModal .modal-content').getBoundingClientRect(),b=document.querySelector('#fichaRapidaModal .modal-body');return c.left>=0&&c.right<=innerWidth+1&&c.top>=0&&c.bottom<=innerHeight+1&&b.scrollWidth<=b.clientWidth+1;", 3000), `${medio}: el resumen del ${name} cabe en la pantalla`);
      await foto(name + '-' + (w < 500 ? 'movil' : 'escritorio'));
      await key('Escape', 27); check(await until(cerrada), `${medio}: Escape cierra el resumen del ${name}`);
      check(await until("return document.activeElement?.hasAttribute('data-ficha');", 2000), `${medio}: el foco vuelve al ${name}`);
      await key('Enter', 13); check(await until(abierta), `${medio}: Enter vuelve a abrir el ${name}`);
      await sleep(400); await clic('#fichaRapidaModal .modal-footer [data-bs-dismiss]'); check(await until(cerrada), `${medio}: «Cerrar» cierra el ${name}`);
    }
  }
  await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 900, deviceScaleFactor: 1, mobile: false });
  {
    await go(route); await ev("window.anterior=document.querySelector('main [data-ficha]');const i=document.querySelector('main form[method=get] input[name=q],main form[method=get] input[name=Q]');i.value=(window.anterior.querySelector('strong')||window.anterior).textContent.trim().split(/\\s+/)[0];i.dispatchEvent(new Event('input',{bubbles:true}));");
    check(await until("return !!document.querySelector('main [data-ficha]')&&!window.anterior?.isConnected;"), `La búsqueda actualiza el listado de ${name}`);
    await sleep(600); await clic('main [data-ficha]'); check(await until(abierta), `El resumen del ${name} abre después de buscar`);
  }
  if (name === 'contrato') {
    // Solo abre la ventana de aumento: no registra nada.
    await go(route); await ev("document.querySelector('main [data-ficha*=\"/Aumento/\"]').click();");
    check(await until("const f=document.getElementById('form-aumento');return !!f&&!!f.desde.value&&/-(01|16)$/.test(f.desde.value)&&!f.checkValidity()&&document.querySelectorAll('#fichaRapidaModal tbody tr').length>0;"), 'La ventana de aumento propone el inicio de un periodo y exige el salario');
    check(await ev("const b=document.querySelector('#fichaRapidaModal .modal-body');return b.scrollWidth<=b.clientWidth+1;"), 'La ventana de aumento cabe a lo ancho'); await sleep(400); await foto('aumento');
  }
  if (name === 'contrato') {
    await send('Page.navigate', { url: base + '/Nomina/SalarioMinimo' });
    check(await until("const f=document.getElementById('m-minimo')?.form;return !!f&&f.checkValidity()&&f.auxilio.value>0&&document.documentElement.scrollWidth<=innerWidth+1;"), 'El salario mínimo y el subsidio se muestran cargados y caben en la pantalla'); await foto('salario-minimo');
  }
  if (name === 'colaborador') {
    // Captura: «Recalcular» pide confirmar por encima de la ventana y envía una vez. El envío se intercepta para no tocar valores reales.
    await send('Page.navigate', { url: base + '/Nomina/Captura?periodoId=264' });
    await until("return document.readyState==='complete'&&document.querySelectorAll('#cp-personas tbody tr').length>0;"); await sleep(400);
    if (await ev("const m=document.querySelector('#cp-personas .valor-manual-marca');m?.closest('tr').querySelector('[data-ficha]').setAttribute('data-prueba-captura','');return !!m;")) {
      await clic('[data-prueba-captura]'); check(await until("return !!document.querySelector('#fichaRapidaModal.show #form-restaurar');"), 'La captura abre con Recalcular'); await sleep(500);
      await ev("window.envios=[];window.addEventListener('submit',e=>{if(!e.defaultPrevented){e.preventDefault();window.envios.push(Object.fromEntries(new FormData(e.target)));}});");
      await clic('[form="form-restaurar"]'); await until("return document.querySelector('#confirmModal').classList.contains('show');"); await sleep(500);
      if (process.env.CAPTURA_PNG) require('fs').writeFileSync(process.env.CAPTURA_PNG, Buffer.from((await send('Page.captureScreenshot')).data, 'base64'));
      check(await ev("const b=document.querySelector('#confirmAccept'),r=b.getBoundingClientRect();return b.contains(document.elementFromPoint(r.x+r.width/2,r.y+r.height/2));"), 'La confirmación de Recalcular queda por encima de la captura');
      await clic('#confirmModal [data-bs-dismiss]'); await sleep(600);
      check(await ev("return window.envios.length===0&&document.querySelector('#fichaRapidaModal').classList.contains('show')&&!document.querySelector('#confirmModal').classList.contains('show');"), 'Cancelar no envía y conserva la captura');
      await clic('[form="form-restaurar"]'); await until("return document.querySelector('#confirmModal').classList.contains('show');"); await sleep(500);
      await clic('#confirmAccept'); await sleep(600);
      check(await ev("return window.envios.length===1&&!!window.envios[0].version&&!!window.envios[0].contratoId&&window.envios[0].periodoId==='264';"), 'Recalcular envía una sola vez los datos de la persona');
    }
    // Comprobantes: las casillas sirven aunque la nómina esté sin aprobar. El XML se intercepta: generarlo asigna consecutivos.
    await send('Page.navigate', { url: base + '/Nomina/Comprobantes?mes=2026-12' });
    check(await until("return document.readyState==='complete'&&document.querySelectorAll('[data-cp-elegir]').length>2&&!document.querySelector('.cp-marca input:disabled');"), 'Las casillas de comprobantes están habilitadas');
    await sleep(500); await clic('[data-cp-elegir]');
    check(await ev("const t=document.querySelector('[data-cp-todos]');return document.querySelector('[data-cp-imprimir-mes] span').textContent==='Imprimir seleccionados (1)'&&document.querySelector('[data-cp-xml-texto]').textContent==='XML seleccionados (1)'&&t.indeterminate;"), 'Marcar a una persona cambia imprimir y XML');
    check(await ev("const m=[...document.querySelectorAll('[data-cp-elegir]:checked')].filter(c=>c.dataset.enviable==='true').length;return document.querySelector('[data-cp-enviar-varios]').disabled===(m===0);"), 'El correo solo se habilita para quien se le puede enviar');
    check(await ev("const real=window.fetch;let cuerpo='';window.fetch=(u,o)=>{cuerpo=String(o.body);return Promise.reject(new Error('Interceptado'));};document.querySelector('[data-cp-xml-texto]').closest('form').requestSubmit();await new Promise(r=>setTimeout(r,200));window.fetch=real;return cuerpo.includes('contratos='+document.querySelector('[data-cp-elegir]:checked').closest('tr').dataset.cpFila)&&cuerpo.split('contratos=').length===2;"), 'El XML pide solo a la persona marcada');
    check(await ev("const h=await(await fetch(document.querySelector('[data-cp-imprimir-mes]').href)).text();return new DOMParser().parseFromString(h,'text/html').querySelectorAll('.cp-hoja').length===1;"), 'Imprimir seleccionados abre solo el comprobante marcado');
    await ev("scrollTo(0,0);"); await clic('[data-cp-todos]');
    check(await ev("const c=[...document.querySelectorAll('[data-cp-elegir]')],hojas=c.filter(x=>x.dataset.hoja).length,h=await(await fetch(document.querySelector('[data-cp-imprimir-mes]').href)).text();return c.every(x=>x.checked)&&new DOMParser().parseFromString(h,'text/html').querySelectorAll('.cp-hoja').length===hojas;"), 'La casilla general marca a todos y se imprimen todos');
    await clic('[data-cp-todos]'); check(await ev("return !document.querySelector('[data-cp-elegir]:checked')&&document.querySelector('[data-cp-imprimir-mes] span').textContent==='Imprimir todos';"), 'Desmarcar la casilla general restaura los botones');
  }
  check(errors.length === 0, `Sin errores de JavaScript en ${route}` + (errors.length ? ': ' + errors[0] : ''));
  socket.close(); await fetch(cdp + '/json/close/' + page.id); return failures;
}
const listo = async () => { for (let n = 0; n < 60; n++) { try { await fetch(cdp + '/json/version'); return; } catch { await sleep(250); } } throw new Error('Chrome no responde'); };
listo().then(() => Promise.all([['contrato', '/Nomina/Contratos'], ['colaborador', '/Nomina/Empleados'], ['equipo', '/ActivoFijo/Equipos']].map(r => recorrer(...r))))
  .then(f => process.exit(f.some(n => n) ? 1 : 0)).catch(e => { console.error('FALLA: ' + e.message); process.exit(1); });
