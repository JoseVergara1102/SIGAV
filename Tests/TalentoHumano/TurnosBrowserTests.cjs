// Navegador local por CDP contra el host de pruebas (--turnos --servir). Uso: node TurnosBrowserTests.cjs <cdp> <prefijo> <carpeta>
const fs = require('node:fs'), path = require('node:path');
const base = 'http://127.0.0.1:5196', [cdp, prefijo, salida] = process.argv.slice(2);
const espera = ms => new Promise(r => setTimeout(r, ms));
(async () => {
  const pagina = (await (await fetch(cdp + '/json/list')).json()).find(p => p.type === 'page');
  const ws = new WebSocket(pagina.webSocketDebuggerUrl); await new Promise((a, b) => { ws.onopen = a; ws.onerror = b; });
  let n = 0; const pend = new Map(), errores = [];
  ws.onmessage = ({ data }) => { const m = JSON.parse(data); if (m.id) { const t = pend.get(m.id); pend.delete(m.id); m.error ? t[1](Error(m.error.message)) : t[0](m.result); } if (m.method === 'Runtime.exceptionThrown') errores.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text); };
  const cmd = (method, params = {}) => new Promise((a, b) => { pend.set(++n, [a, b]); ws.send(JSON.stringify({ id: n, method, params })); });
  const js = async e => { const r = await cmd('Runtime.evaluate', { expression: `(async()=>{${e}})()`, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description); return r.result.value; };
  const ok = (v, m) => { if (!v) throw Error(m); console.log('OK: ' + m); };
  const hasta = async (e, m) => { for (let i = 0; i < 80; i++) { try { if (await js('return ' + e)) return; } catch { } await espera(100); } throw Error('Tiempo agotado: ' + m); };
  const ir = async r => { await cmd('Page.navigate', { url: base + r }); await espera(250); await hasta('document.readyState==="complete"', r); await espera(250); };
  const tam = (width, height, mobile = false) => cmd('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile });
  const foto = async f => fs.writeFileSync(path.join(salida, f + '.png'), Buffer.from((await cmd('Page.captureScreenshot', { format: 'png' })).data, 'base64'));
  const raton = async (type, x, y, buttons = 1) => cmd('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons, clickCount: 1 });
  const centro = (fila, dia) => js(`const c=document.querySelectorAll('[data-emp]')[${fila}].querySelector('[data-dia="${dia}"]');c.scrollIntoView({block:'nearest',inline:'nearest'});const r=c.getBoundingClientRect();return [r.x+r.width/2,r.y+r.height/2]`);
  const chips = (fila, dia) => js(`return [...document.querySelectorAll('[data-emp]')[${fila}].querySelectorAll('[data-dia="${dia}"] .tq-chip')].map(c=>c.firstChild.textContent).join()`);
  await cmd('Page.enable'); await cmd('Runtime.enable'); await tam(1440, 900);
  await ir('/Cuenta/Login'); await js(`document.querySelector('[name=usuario]').value='admin';document.querySelector('[name=pass]').value='123';document.querySelector('[name=pass]').form.submit()`); await espera(1500);
  const q = '&q=' + prefijo, cuadro = '/TalentoHumano/Turnos?vista=mes&fecha=2027-07-01' + q;
  await ir(cuadro);
  await js(`document.querySelector('[data-codigo=D][data-tool]').click()`);
  const [x1, y1] = await centro(0, '2027-07-05'), [x2, y2] = await centro(1, '2027-07-08');
  await raton('mousePressed', x1, y1); await raton('mouseMoved', (x1 + x2) / 2, y1); await raton('mouseMoved', x2, y2); await foto('arrastre'); await raton('mouseReleased', x2, y2, 0);
  await hasta(`document.querySelector('[data-tq-estado]').textContent.includes('8 turnos')`, 'guardado del arrastre'); ok(await chips(0, '2027-07-05') === 'D' && await chips(1, '2027-07-08') === 'D', 'Arrastrar llena el bloque de personas y días');
  await js(`document.querySelector('[data-tool="0"]').click()`); const [x3, y3] = await centro(1, '2027-07-08'); await raton('mousePressed', x3, y3); await raton('mouseReleased', x3, y3, 0);
  await hasta(`document.querySelector('[data-tq-estado]').textContent.includes('retirado')`, 'borrado'); ok(await chips(1, '2027-07-08') === '', 'Borrar quita el turno');
  await js(`document.querySelector('[data-tool=""]').click();document.querySelectorAll('[data-emp]')[0].querySelector('[data-dia="2027-07-05"]').click()`); ok(await js(`return document.querySelector('[data-tq-detalle]').open&&document.querySelector('[data-lista]').textContent.includes('07:00 a 19:00')`), 'Un clic en Ver abre el detalle'); await foto('detalle'); await js(`document.querySelector('[data-tq-detalle] [data-cerrar]').click()`);
  await js(`document.querySelectorAll('[data-tq-persona]').forEach(c=>c.checked=true);document.querySelector('[data-tq-patron]').click();for(const c of 'DNLL')document.querySelector('[data-paso][data-codigo="'+c+'"]').click();document.querySelector('[data-escalonar]').value=2;document.querySelector('[data-reemplazar]').checked=true`); await foto('secuencia');
  await js(`document.querySelector('[data-aplicar]').click()`); await hasta(`!document.querySelector('[data-tq-secuencia]').open`, 'secuencia'); ok(await chips(0, '2027-07-01') === 'D' && await chips(0, '2027-07-02') === 'N' && await chips(1, '2027-07-01') === '' && await chips(1, '2027-07-03') === 'D', 'La secuencia escalonada se aplica desde la pantalla'); await foto('mes');
  await js(`const c=document.querySelectorAll('[data-emp]')[0].querySelector('[data-dia="2027-07-01"]');c.focus();c.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowRight',bubbles:true}))`); ok(await js(`return document.activeElement.dataset.dia==='2027-07-02'`), 'Las flechas mueven entre días');
  // Ventana Configurar turnos
  const sigla = 'Q' + prefijo.slice(-3).toUpperCase(), aviso = `document.querySelector('[data-tipo-estado]').textContent`;
  await js(`document.querySelector('[data-codigo=M][data-tool]').click();document.querySelector('[data-tq-configurar]').click()`);
  ok(await js(`const f=document.querySelector('[data-tq-tipo]').elements;return document.querySelector('[data-tq-config]').open&&f.Nombre.value==='Mañana'&&f.HoraInicio.value!==''`), 'Configurar abre el turno elegido'); await foto('configurar'); await js(`document.documentElement.dataset.bsTheme='dark'`); await espera(400); await foto('configurar-oscuro'); await js(`document.documentElement.dataset.bsTheme='light'`);
  ok(await js(`document.querySelector('[data-tq-config] [data-codigo=D]').click();const f=document.querySelector('[data-tq-tipo]');return !document.querySelector('[data-tipo-programados]').hidden&&!f.elements.actualizar.checked&&/\\d+ turnos ya programados/.test(document.querySelector('[data-tipo-programados-texto]').textContent)`), 'La opción de actualizar aparece sin marcar'); await foto('configurar-actualizar');
  await js(`document.querySelector('[data-tipo="0"]').click();const f=document.querySelector('[data-tq-tipo]');f.elements.Nombre.value='Prueba '+'${sigla}';f.elements.Codigo.value='${sigla}';f.elements.HoraInicio.value='21:00';f.elements.HoraFin.value='05:30';f.elements.DescansoMinutos.value=30;f.elements.HoraFin.dispatchEvent(new Event('input',{bubbles:true}))`);
  ok(await js(`return document.querySelector('[data-tipo-horas]').textContent==='8 horas por turno. Termina al día siguiente.'`), 'La ventana calcula las horas'); await foto('configurar-nuevo');
  await js(`document.querySelector('[data-tipo-guardar]').click()`); await hasta(`${aviso}.includes('guardado')`, 'crear turno');
  ok(await js(`return !!document.querySelector('[data-tool][data-codigo="${sigla}"]')&&!!document.querySelector('[data-paso][data-codigo="${sigla}"]')&&document.querySelector('[data-tool].active').dataset.codigo==='M'`), 'El turno nuevo aparece en el cuadro y en la secuencia');
  await js(`const f=document.querySelector('[data-tq-tipo]');f.elements.HoraFin.value='06:00';document.querySelector('[data-tipo-guardar]').click()`); await hasta(`document.querySelector('[data-tq-config] [data-codigo="${sigla}"]').dataset.fin==='06:00'`, 'cambiar horas'); ok(true, 'Cambiar las horas actualiza la lista');
  await hasta(`${aviso}.includes('guardado')`, 'segundo guardado'); await js(`document.querySelector('[data-tipo-eliminar]').click();document.querySelector('[data-tipo-eliminar]').click()`); await hasta(`${aviso}.includes('eliminado')`, 'eliminar turno'); ok(await js(`return !document.querySelector('[data-codigo="${sigla}"]')`), 'Eliminar retira el turno');
  await js(`document.querySelector('[data-tq-config] [data-cerrar]').click()`);
  const emp = await js(`return document.querySelectorAll('[data-emp]')[0].dataset.emp`);
  const rutas = [['semana', '/TalentoHumano/Turnos?vista=semana&fecha=2027-07-12' + q], ['persona', `/TalentoHumano/Turnos/Colaborador/${emp}?fecha=2027-07-01`], ['horas', '/TalentoHumano/Turnos/Horas?vista=quincena&fecha=2027-07-01' + q], ['tipos', '/TalentoHumano/Turnos/Tipos'], ['editar', `/TalentoHumano/Turnos/Registrar?empleadoId=${emp}&dia=2027-08-02`], ['todos', '/TalentoHumano/Turnos?vista=mes&fecha=2027-07-01']];
  for (const [nombre, ruta] of rutas) { await ir(ruta); await foto(nombre); ok(await js('return document.documentElement.scrollWidth<=innerWidth+1'), nombre + ' sin desborde horizontal'); }
  await ir(rutas[4][1]); await js(`document.querySelector('[data-nombre=Noche]').click()`); ok(await js(`const f=document.querySelector('[data-horario]').form;return f.elements.Inicio.value==='2027-08-02T19:00'&&f.elements.Fin.value==='2027-08-03T07:00'`), 'El horario definido completa las fechas');
  await js(`localStorage.setItem('sigav.theme','dark')`); await ir(cuadro); await espera(500); await foto('oscuro'); await js(`localStorage.setItem('sigav.theme','light')`);
  await tam(390, 844, true); for (const [nombre, ruta] of [['movil-mes', cuadro], ['movil-persona', rutas[1][1]], ['movil-horas', rutas[2][1]]]) { await ir(ruta); await foto(nombre); ok(await js('return document.documentElement.scrollWidth<=innerWidth+1'), nombre + ' sin desborde horizontal'); }
  await ir(cuadro); await js(`document.querySelector('[data-tq-configurar]').click()`); await foto('movil-configurar'); ok(await js(`const d=document.querySelector('[data-tq-config]');return d.scrollWidth<=d.clientWidth+1`), 'La ventana cabe en el celular');
  ok(!errores.length, 'Sin errores de JavaScript ' + errores.join(' | ')); ws.close();
})().catch(e => { console.error('FALLO: ' + e.message); process.exit(1); });
