// Calendario de mantenimientos en navegador. Uso: node <archivo> <url> <cdp> <usuario> <carpeta>
// Requiere el host de pruebas (--calendario --servir) y Chromium con CDP.
const fs = require('node:fs'), path = require('node:path');
const [base, cdp, usuario, carpeta] = process.argv.slice(2);
const sleep = ms => new Promise(r => setTimeout(r, ms));
(async () => {
  fs.mkdirSync(carpeta, { recursive: true });
  const target = (await (await fetch(cdp + '/json/list')).json()).find(t => t.type === 'page');
  const ws = new WebSocket(target.webSocketDebuggerUrl); await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = no; });
  let id = 0; const pending = new Map(), errors = [];
  ws.onmessage = ({ data }) => { const m = JSON.parse(data); if (m.id) { const p = pending.get(m.id); pending.delete(m.id); m.error ? p.no(new Error(m.error.message)) : p.ok(m.result); } if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text); };
  const send = (method, params = {}) => new Promise((ok, no) => { pending.set(++id, { ok, no }); ws.send(JSON.stringify({ id, method, params })); });
  const ev = async expression => { const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; };
  const check = (ok, msg) => { if (!ok) throw new Error(msg); console.log('OK: ' + msg); };
  const until = async e => { for (let n = 0; n < 80; n++) { try { if (await ev(e)) return; } catch { /* navegación en curso */ } await sleep(100); } throw new Error('Tiempo agotado: ' + e); };
  const go = async url => { await ev('window.__previa=true'); await send('Page.navigate', { url: base + url }); await until('!window.__previa && document.readyState==="complete"'); await sleep(250); };
  const size = (width, height, mobile = false) => send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile });
  const foto = async nombre => { const h = await ev('document.documentElement.scrollHeight'); const r = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width: await ev('innerWidth'), height: Math.min(h, 2600), scale: 1 } }); fs.writeFileSync(path.join(carpeta, nombre + '.png'), Buffer.from(r.data, 'base64')); };
  await send('Runtime.enable'); await send('Page.enable'); await size(1440, 900);
  await go('/Cuenta/Login'); await ev(`document.querySelector('[name=usuario]').value=${JSON.stringify(usuario)};document.querySelector('[name=pass]').value='123';window.__previa=true;document.querySelector('[name=pass]').form.requestSubmit()`); await until('!window.__previa && document.readyState==="complete"');
  const M = '/ActivoFijo/Mantenimientos', prefijo = 'AFTEST_' + usuario.split('_')[1];
  for (const vista of ['mes', 'semana', 'lista']) { await go(`${M}/Agenda?vista=${vista}&q=${prefijo}`); check(await ev('document.querySelectorAll("[data-mt-orden]").length>0&&document.documentElement.scrollWidth<=innerWidth+1'), 'Vista ' + vista + ' con órdenes y sin desbordamiento'); await foto('agenda-' + vista); }
  await go(`${M}/Agenda?q=${prefijo}`);
  await ev('document.querySelector("[data-mt-orden][data-movible=true]").click()'); await until('document.getElementById("mtOrdenModal").classList.contains("show")'); await sleep(400);
  check(await ev('document.querySelector("[data-mt=equipo]").textContent.length>0&&document.querySelector("[data-mt-abrir]").href.includes("/Detalle/")'), 'El resumen de la orden se abre sin salir del calendario'); await foto('resumen');
  await ev('bootstrap.Modal.getInstance(document.getElementById("mtOrdenModal")).hide()'); await sleep(500);
  const movida = await ev(`(()=>{const o=[...document.querySelectorAll('.mt-day>[data-movible=true]')].pop();const d=[...document.querySelectorAll('[data-futuro=true]')].filter(x=>x.dataset.mtDia!==o.dataset.fecha).pop();const t=new DataTransfer();o.dispatchEvent(new DragEvent('dragstart',{bubbles:true,dataTransfer:t}));d.dispatchEvent(new DragEvent('dragover',{bubbles:true,cancelable:true,dataTransfer:t}));const marcado=d.classList.contains('is-drop');d.dispatchEvent(new DragEvent('drop',{bubbles:true,cancelable:true,dataTransfer:t}));o.dispatchEvent(new DragEvent('dragend',{bubbles:true}));return{id:o.dataset.mtOrden,dia:d.dataset.mtDia,marcado}})()`);
  await until('document.getElementById("mtOrdenModal").classList.contains("show")'); check(movida.marcado && await ev('document.getElementById("mtFecha").value') === movida.dia, 'Arrastrar una orden propone la nueva fecha');
  await sleep(400); await ev('document.getElementById("mtMotivo").value="Movida al arrastrar";window.__previa=true;document.querySelector("[data-mt-reprogramar]").requestSubmit()'); await until('!window.__previa && document.readyState==="complete"');
  check(await ev(`location.pathname.endsWith('/Agenda')&&document.querySelector('[data-mt-orden="${movida.id}"]').closest('[data-mt-dia]').dataset.mtDia===${JSON.stringify(movida.dia)}`), 'La orden queda en el nuevo día y se conserva el calendario'); await foto('agenda-movida');
  await ev('(()=>{const s=document.getElementById("agendaTipo");s.value="Correctivo";s.dispatchEvent(new Event("change",{bubbles:true}))})()'); await until('location.search.includes("tipo=Correctivo")&&!document.querySelector("[data-mt-orden]")'); check(true, 'Los filtros se aplican al cambiarlos');
  await go(M + '/Masiva'); await ev(`(()=>{const b=document.getElementById('mtBuscar');b.value=${JSON.stringify(prefijo + ' equipo 1')};b.dispatchEvent(new Event('input',{bubbles:true}));document.querySelector('[data-mt-marcar=true]').click()})()`);
  const elegidos = await ev('document.querySelectorAll("#mtEquipos input:checked").length'); check(elegidos > 0 && elegidos < 10 && await ev('!document.querySelector("[data-mt-previa]").disabled'), 'Filtra y selecciona equipos visibles (' + elegidos + ')');
  await ev('window.__previa=true;document.querySelector("[data-mt-previa]").click()'); await until('!window.__previa && !!document.getElementById("previa")'); await sleep(300);
  check(await ev('!document.querySelector("[data-mt-confirmar]").disabled'), 'La vista previa habilita la confirmación'); await foto('masiva');
  await ev('(()=>{const p=document.getElementById("PorDia");p.value=9;p.dispatchEvent(new Event("input",{bubbles:true}))})()'); check(await ev('document.querySelector("[data-mt-confirmar]").disabled'), 'Cambiar los datos obliga a repetir la vista previa');
  await go(`${M}?misOrdenes=false&q=${prefijo}`); await foto('listado'); const orden = await ev('document.querySelector("a[href*=\'/Detalle/\']").getAttribute("href")'); await go(orden); await foto('detalle');
  await size(390, 844, true); for (const [ruta, nombre] of [[`${M}/Agenda?q=${prefijo}`, 'movil-agenda'], [M + '/Masiva', 'movil-masiva'], [`${M}?misOrdenes=false&q=${prefijo}`, 'movil-listado'], [orden, 'movil-detalle']]) { await go(ruta); await foto(nombre); check(await ev('document.documentElement.scrollWidth<=innerWidth+1'), 'Sin desbordamiento en teléfono: ' + nombre); }
  await size(1440, 900); await go(`${M}/Agenda?q=${prefijo}`); await ev('document.documentElement.dataset.bsTheme="dark"'); await sleep(300); await foto('agenda-oscuro');
  check(errors.length === 0, 'Sin errores de JavaScript ' + errors.join(' | ')); ws.close(); console.log('RESULTADO: calendario de mantenimientos aprobado en navegador.');
})().catch(e => { console.error(e); process.exit(1); });
