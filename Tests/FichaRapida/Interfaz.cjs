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
  check(errors.length === 0, `Sin errores de JavaScript en ${route}` + (errors.length ? ': ' + errors[0] : ''));
  socket.close(); await fetch(cdp + '/json/close/' + page.id); return failures;
}
const listo = async () => { for (let n = 0; n < 60; n++) { try { await fetch(cdp + '/json/version'); return; } catch { await sleep(250); } } throw new Error('Chrome no responde'); };
listo().then(() => Promise.all([['contrato', '/Nomina/Contratos'], ['colaborador', '/Nomina/Empleados'], ['equipo', '/ActivoFijo/Equipos']].map(r => recorrer(...r))))
  .then(f => process.exit(f.some(n => n) ? 1 : 0)).catch(e => { console.error('FALLA: ' + e.message); process.exit(1); });
