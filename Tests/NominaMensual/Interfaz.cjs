// Navegador local mediante CDP; no instala paquetes ni modifica datos.
const fs = require('node:fs');
const path = require('node:path');
const base = 'http://127.0.0.1:5212';
const cdp = process.argv[2] || 'http://127.0.0.1:9234';
const output = path.resolve('artifacts/nomina-ui');
const session = JSON.parse(fs.readFileSync(path.join(output, 'sesion.json'), 'utf8'));
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
  const pages = await (await fetch(cdp + '/json/list')).json();
  const socket = new WebSocket(pages.find(p => p.type === 'page').webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  let next = 0;
  const pending = new Map(), errors = [];
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.id) { const task = pending.get(message.id); pending.delete(message.id); message.error ? task.reject(new Error(message.error.message)) : task.resolve(message.result); }
    if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => { const id = ++next; pending.set(id, { resolve, reject }); socket.send(JSON.stringify({ id, method, params })); });
  const evaluate = async expression => {
    const result = await send('Runtime.evaluate', { expression: '(async()=>{' + expression + '})()', returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
    return result.result.value;
  };
  const check = (valid, message) => { if (!valid) throw new Error(message); console.log('OK: ' + message); };
  await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
  const separator = session.Cookie.indexOf('=');
  await send('Network.setCookie', { name: session.Cookie.slice(0, separator), value: session.Cookie.slice(separator + 1), url: base, httpOnly: true });
  async function go(route) {
    await send('Page.navigate', { url: base + route });
    for (let n = 0; n < 120; n++) {
      await sleep(150);
      if (await evaluate(`return location.pathname === ${JSON.stringify(route.split('?')[0])} && document.readyState === 'complete' && !!document.querySelector('#institutionalMenu');`)) return;
    }
    throw new Error('No cargó ' + route);
  }
  async function screenshot(name) {
    const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
    fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
  }
  await send('Emulation.setDeviceMetricsOverride', { width: 1540, height: 1020, deviceScaleFactor: 1, mobile: false });
  await go('/Nomina/Empleados?q=' + session.Tag);
  check(await evaluate("return document.querySelectorAll('.nm-person').length === 2;"), 'El directorio presenta las personas con sus contratos');
  await evaluate("document.querySelector('[data-nm-density]').click();");
  check(await evaluate("return document.querySelector('.nm-data-card').classList.contains('nm-is-compact');"), 'La densidad de la tabla cambia sin recargar');
  await screenshot('colaboradores-escritorio');
  await go(`/Nomina/Liquidaciones?empresaId=${session.EmpresaId}&mes=2094-02`);
  check(await evaluate("return document.querySelectorAll('#nm-pagos-mes tbody tr').length === 2;"), 'El resumen mensual muestra un resultado por persona');
  const detail = await evaluate("return document.querySelector('.nm-period-card a[href*=\"/Detalle/\"]').getAttribute('href');");
  await evaluate("const input=document.querySelector('[data-nm-filter]');input.value='SinCoincidenciasExactas';input.dispatchEvent(new Event('input',{bubbles:true}));");
  check(await evaluate("return [...document.querySelectorAll('#nm-pagos-mes tbody tr')].every(r=>r.hidden)&&!document.querySelector('.nm-table-empty').hidden;"), 'La búsqueda inmediata identifica resultados vacíos');
  await evaluate("const input=document.querySelector('[data-nm-filter]');input.value='';input.dispatchEvent(new Event('input',{bubbles:true}));");
  await screenshot('liquidacion-mensual-escritorio');
  await go(detail);
  await evaluate("document.querySelector('[data-ficha]').click();for(let i=0;i<80&&!document.querySelector('#fichaRapidaModal.show .pago-neto');i++)await new Promise(r=>setTimeout(r,100));");
  const ventana = await evaluate("const m=document.querySelector('#fichaRapidaModal');return m.classList.contains('show')+' '+(m.querySelector('.pago-neto')?'pago':m.textContent.slice(0,200));");
  check(ventana === 'true pago', 'La ventana de cada colaborador muestra sus conceptos y el total: ' + ventana);
  await screenshot('desglose-escritorio');
  await go('/Nomina/Contratos?q=' + session.Tag);
  const espera = "const m=document.querySelector('#fichaRapidaModal');const hasta=async s=>{for(let i=0;i<80&&!m.querySelector(s);i++)await new Promise(r=>setTimeout(r,100));return !!m.querySelector(s);};";
  const actualizado = await evaluate(espera + "document.querySelector('[data-ficha*=\"Contratos/Actualizar\"]').click();await hasta('#n-provision');m.querySelector('#n-provision').value='1200';m.querySelector('.modal-footer [type=submit]').click();return await hasta('.alert-success')&&m.textContent.includes('1.200')&&location.pathname==='/Nomina/Contratos';");
  check(actualizado, 'Actualizar contrato guarda sin salir de la ventana');
  const liquidado = await evaluate(espera + "document.querySelector('[data-ficha*=\"Contratos/Liquidar\"]').click();return await hasta('#l-retiro');");
  check(liquidado, 'Liquidar contrato abre su ventana');
  await screenshot('contrato-liquidar');
  await go('/Nomina/Contratos/Registrar');
  check(await evaluate("return document.querySelectorAll('.nm-form-section').length >= 4 && !!document.querySelector('[data-nm-progress]');"), 'El contrato organiza sus datos en secciones con progreso');
  await screenshot('formulario-contrato');
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
  for (const [name, route] of [['colaboradores-movil','/Nomina/Empleados?q='+session.Tag],['liquidacion-mensual-movil',`/Nomina/Liquidaciones?empresaId=${session.EmpresaId}&mes=2094-02`]]) {
    await go(route);
    check(await evaluate('return document.documentElement.scrollWidth <= innerWidth + 2;'), 'La pantalla móvil contiene sus tablas sin desbordar la página: '+name);
    await screenshot(name);
  }
  check(errors.length === 0, 'La interacción no genera errores de JavaScript');
  socket.close();
  fs.writeFileSync(path.join(output, 'detener'), 'terminar');
  console.log('RESULTADO: interfaz de Nómina verificada en escritorio y móvil. Capturas en artifacts/nomina-ui.');
})().catch(error => { console.error(error.message); process.exit(1); });
