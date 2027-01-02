// Menú flotante, selector de módulos y barra superior. Lo lanza Tests/FichaRapida; no modifica datos.
const cdp = 'http://127.0.0.1:' + process.argv[2], base = process.argv[3];
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
async function pestana(prueba) {
  const page = await (await fetch(cdp + '/json/new?about:blank', { method: 'PUT' })).json();
  const socket = new WebSocket(page.webSocketDebuggerUrl); await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  let next = 0, fallas = 0; const pending = new Map(), errors = [];
  socket.onmessage = ({ data }) => { const m = JSON.parse(data); if (m.id) { const t = pending.get(m.id); pending.delete(m.id); m.error ? t.reject(new Error(m.error.message)) : t.resolve(m.result); } if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text); };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
  const ev = async e => { const r = await send('Runtime.evaluate', { expression: '(async()=>{' + e + '})()', returnByValue: true, awaitPromise: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description); return r.result.value; };
  const check = async (e, texto) => { let ok = false; for (let t = 0; t < 4000 && !ok; t += 100) { ok = await ev(e).catch(() => false); if (!ok) await sleep(100); } if (!ok) fallas++; console.log((ok ? 'OK: ' : 'FALLA: ') + texto); };
  const key = async (name, code, modifiers = 0) => { for (const type of ['keyDown', 'keyUp']) await send('Input.dispatchKeyEvent', { type, key: name, code: name.length === 1 ? 'Key' + name.toUpperCase() : name, windowsVirtualKeyCode: code, modifiers }); };
  const vista = (width, height) => send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: width < 600 });
  const clic = async s => { const p = await ev(`const e=document.querySelector(${JSON.stringify(s)});e.scrollIntoView({block:'nearest',behavior:'instant'});await new Promise(r=>setTimeout(r,300));const r=e.getBoundingClientRect();return{x:r.x+r.width/2,y:r.y+r.height/2}`); for (const type of ['mousePressed', 'mouseReleased']) await send('Input.dispatchMouseEvent', { type, ...p, button: 'left', clickCount: 1 }); };
  const ir = async r => { await ev('window.anterior=1'); await send('Page.navigate', { url: base + r }); for (let n = 0; n < 100; n++) { await sleep(100); if (await ev(`return !window.anterior&&document.readyState==='complete'&&!!document.getElementById('institutionalMenu')`).catch(() => false)) break; } await ev("document.querySelectorAll('.modal.show [data-bs-dismiss]').forEach(b=>b.click())"); await sleep(400); };
  await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable'); await send('Emulation.setFocusEmulationEnabled', { enabled: true });
  for (const c of process.env.SIGAV_COOKIES.split('\n')) { const i = c.indexOf('='); await send('Network.setCookie', { name: c.slice(0, i), value: c.slice(i + 1), url: base, httpOnly: true }); }
  await prueba({ ev, check, key, vista, clic, ir });
  if (errors.length) { fallas++; console.log('FALLA: JavaScript: ' + errors[0]); }
  socket.close(); await fetch(cdp + '/json/close/' + page.id); return fallas;
}
const ancho = n => `return Math.round(document.getElementById('sidebar').getBoundingClientRect().width)===${n}`;
const cabe = 'return document.documentElement.scrollWidth<=innerWidth+1';
async function escritorio({ ev, check, key, vista, clic, ir }) {
  await vista(1440, 900); await ir('/Nomina/Contratos');
  await check(ancho(276), 'Menú expandido de 276 px');
  await check("return !document.querySelector('.nm-workflow,.iv-nav')", 'Una sola navegación por página');
  await check("const c=document.querySelector('#institutionalMenu [aria-current=page]');return c?.textContent.includes('Contratos')&&c.getClientRects().length>0", 'La página actual está visible y marcada');
  await clic('.module-switch-button');
  await check("const m=document.querySelector('.module-switch-menu'),r=m.getBoundingClientRect(),e=document.elementFromPoint(r.x+40,r.y+60);return m.classList.contains('show')&&r.bottom<=innerHeight&&m.contains(e)&&m.querySelectorAll('.module-option').length>5", 'El selector muestra todos los módulos por encima del menú');
  await key('Escape', 27); await check("return !document.querySelector('.module-switch-menu').classList.contains('show')", 'Escape cierra el selector');
  await clic('.module-switch-button'); await clic('.module-option[data-module=th]');
  await check("return document.readyState==='complete'&&document.getElementById('sidebar').dataset.module==='th'", 'Elegir un módulo lo abre directamente');
  await ir('/Nomina/Contratos'); await ev("const i=document.getElementById('moduleSearch');i.value='retiros';i.dispatchEvent(new Event('input',{bubbles:true}))");
  await check("return [...document.querySelectorAll('#institutionalMenu a')].some(a=>a.textContent.includes('Prestaciones')&&a.getClientRects().length)&&![...document.querySelectorAll('#institutionalMenu a')].some(a=>a.textContent.trim()==='Contratos'&&a.getClientRects().length)", 'El filtro abre los grupos con coincidencias y oculta el resto');
  await ev("const i=document.getElementById('moduleSearch');i.value='';i.dispatchEvent(new Event('input',{bubbles:true}))");
  await clic('#navTabRecent'); await check("return !document.getElementById('navPaneRecent').hidden&&document.querySelectorAll('#navRecentLinks a').length>0", 'Recientes muestra lo visitado'); await clic('#navTabFunctions');
  await clic('#sidebarToggle'); await check(ancho(76), 'El menú se contrae a una columna de iconos');
  await check("return [...document.querySelectorAll('#institutionalMenu>li>details>summary>.icon')].every(i=>{const r=i.getBoundingClientRect(),s=document.getElementById('sidebar').getBoundingClientRect();return Math.abs(r.x+r.width/2-s.x-s.width/2)<4})", 'Los iconos quedan centrados');
  await clic('#institutionalMenu>li:nth-child(3) summary');
  await check(ancho(276) .replace(';', '') + "&&document.querySelector('.app-workspace').getBoundingClientRect().x<120&&document.querySelector('#institutionalMenu>li:nth-child(3)>details').open", 'Un grupo se abre por encima sin mover el contenido');
  await key('Escape', 27); await check(ancho(76) + "&&document.activeElement.matches('summary')", 'Escape lo recoge y devuelve el foco');
  await clic('#institutionalMenu>li:nth-child(3) summary'); await clic('main h1'); await check(ancho(76), 'Un clic fuera también lo recoge');
  await ir('/Contabilidad/Panel'); await check(ancho(76), 'La preferencia se conserva al navegar');
  await key('k', 75, 2); await check("return document.getElementById('navCommand').open&&document.activeElement.id==='navCommandInput'", 'Ctrl+K abre el buscador general'); await key('Escape', 27);
  await clic('.user-menu'); await check("return document.querySelector('.user-options').classList.contains('show')", 'El menú de la cuenta abre');
  await ev("document.getElementById('themeToggle').click()"); await check("return document.documentElement.dataset.bsTheme==='dark'&&getComputedStyle(document.getElementById('sidebar')).backgroundColor!=='rgb(255, 255, 255)'", 'El tema oscuro alcanza el menú');
  await ev("document.getElementById('themeToggle').click();document.getElementById('sidebarToggle').click()");
}
async function pequenas({ ev, check, key, vista, clic, ir }) {
  for (const [w, h] of [[1024, 768], [768, 1024], [390, 844], [320, 640]]) for (const r of ['/ActivoFijo/Equipos', '/Contabilidad/Panel']) {
    await vista(w, h); await ir(r); await check(cabe, `${w} px sin desborde: ${r}`);
    await check("return [...document.querySelectorAll('.topbar button')].filter(b=>b.getClientRects().length&&!b.closest('.dropdown-menu')).every(b=>{const r=b.getBoundingClientRect();return r.x>=0&&r.right<=innerWidth+1&&r.width>=40})", `${w} px: la barra superior muestra todos sus controles`);
  }
  await vista(390, 844); await ir('/Nomina/Contratos');
  await check("return document.getElementById('sidebar').inert&&getComputedStyle(document.getElementById('sidebar')).visibility==='hidden'", 'Móvil: menú cerrado y fuera del teclado');
  await clic('#sidebarToggle'); await check("const r=document.getElementById('sidebar').getBoundingClientRect();return r.x>=0&&r.right<=innerWidth&&document.querySelector('.app-workspace').inert", 'Móvil: el menú abre completo');
  await clic('.module-switch-button'); await check("const r=document.querySelector('.module-switch-menu.show').getBoundingClientRect();return r.right<=innerWidth&&r.bottom<=innerHeight", 'Móvil: el selector cabe en la pantalla');
  await key('Escape', 27); await sleep(300); await key('Escape', 27); await check("return !document.body.classList.contains('sidebar-open')&&document.activeElement.id==='sidebarToggle'", 'Móvil: Escape cierra y devuelve el foco');
}
// Apertura rápida de periodos: solo vista previa, nunca envía el formulario.
async function periodos({ ev, check, vista, ir }) {
  await vista(1440, 900); await ir('/Nomina/Periodos/Abrir?mes=2026-12');
  await check("return document.querySelector('#nm-plan tbody td').textContent.trim().startsWith('202612')&&!document.querySelector('[name=Codigo],[name=Nombre]')", 'Abrir periodo propone el código del mes y no lo pide');
  await ev("const m=document.getElementById('mes');m.value='2027-01';m.dispatchEvent(new Event('change',{bubbles:true}))"); await sleep(1500);
  await check("return document.querySelector('#nm-plan tbody td').textContent.trim().startsWith('202701')&&document.querySelector('main form[method=post] [name=mes]').value==='2027-01'", 'Al cambiar el mes se actualizan el plan y lo que se enviará');
}
// Simulador de retiro: solo calcula, no guarda. Usa los dos primeros contratos de la lista.
async function simulador({ ev, check, vista, clic, ir }) {
  await vista(1440, 900); await ir('/Nomina/Retiro');
  const elegir = n => ev(`const f=document.querySelector('[data-nm-retiro]'),s=f.elements.contratoId;s.selectedIndex=${n};s.dispatchEvent(new Event('change',{bubbles:true}))`);
  await elegir(1); await ev("const f=document.querySelector('[data-nm-retiro]');f.elements.retiro.value='2026-12-29';f.elements.causa.value='SinJustaCausa'");
  await check("return !document.querySelector('[data-nm-retiro]').checkValidity()&&!document.querySelector('[data-nm-retiro]').elements.dias.validity.valid", 'El simulador exige decidir si incluye los días laborados');
  await ev("document.querySelector('[data-nm-retiro]').elements.dias.value='no'");
  await clic('[data-nm-retiro] button.btn-primary');
  await check("return document.querySelectorAll('#nm-retiro tbody tr').length>=4&&!document.querySelector('.live-search-error')", 'El simulador de retiro muestra el cálculo');
  await check("const f=document.querySelector('[data-nm-retiro]').elements;return f.retiro.value==='2026-12-29'&&f.causa.value==='SinJustaCausa'&&f.dias.value==='no'&&f.desdePrima.value==='2026-07-01'", 'El simulador conserva lo elegido y propone las bases');
  await elegir(2); await check("const f=document.querySelector('[data-nm-retiro]').elements;return ['variable','diasVacaciones','desdePrima','desdeCesantias'].every(n=>f[n].value==='')", 'Cambiar de persona no arrastra las bases de la anterior');
  await clic('[data-nm-retiro] button.btn-primary'); await check("return new URL(location.href).searchParams.get('diasVacaciones')===''&&document.querySelectorAll('#nm-retiro tbody tr').length>=4", 'La segunda persona se calcula con sus propias bases');
  await ir('/Nomina/Retiro?contratoId=' + await ev("return document.querySelector('[data-nm-retiro]').elements.contratoId.options[1].value") + '&retiro=2001-01-01&causa=Voluntario'); await check("return document.querySelector('main').textContent.includes('dentro de la vigencia')&&document.querySelector('[data-nm-retiro]').elements.retiro.value==='2001-01-01'", 'Una fecha inválida explica el motivo y conserva los datos');
  // La búsqueda automática abre la respuesta aunque el formulario haya cambiado.
  await ir('/Nomina/Retiro'); await ev("const f=document.querySelector('[data-nm-retiro]');f.dataset.liveSearch='on';f.elements.contratoId.selectedIndex=1;f.elements.retiro.value='2026-12-29';f.elements.causa.value='Voluntario';f.elements.dias.value='no';f.requestSubmit()");
  await check("return document.querySelectorAll('#nm-retiro tbody tr').length>=4", 'La búsqueda automática no descarta un resultado válido');
}
Promise.all([pestana(escritorio), pestana(pequenas), pestana(simulador), pestana(periodos)]).then(f => process.exit(f.some(n => n) ? 1 : 0)).catch(e => { console.error('FALLA: ' + e.message); process.exit(1); });
