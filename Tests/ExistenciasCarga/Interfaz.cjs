const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const folder=path.resolve('artifacts/existencias-carga-ui'),session=JSON.parse(fs.readFileSync(path.join(folder,'sesion.json'),'utf8'));
const control=JSON.parse(fs.readFileSync('artifacts/carga-existencias/existencias-movimientos.json','utf8')).Control;
const base='http://127.0.0.1:5247',delay=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-debugging-address=127.0.0.1','--remote-debugging-port=9245','--user-data-dir='+path.join(folder,'perfil-'+Date.now()),'about:blank'],{windowsHide:true,stdio:'ignore'});
 let ws;
 try{
  let page;for(let n=0;n<60;n++){try{page=(await(await fetch('http://127.0.0.1:9245/json/list')).json()).find(p=>p.type==='page');if(page)break;}catch{}await delay(100);}
  if(!page)throw Error('Chrome no disponible para la comprobación.');
  ws=new WebSocket(page.webSocketDebuggerUrl);await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});let id=0;const pending=new Map(),errors=[];
  ws.onmessage=({data})=>{const m=JSON.parse(data);if(m.id){const p=pending.get(m.id);pending.delete(m.id);if(p)m.error?p.reject(Error(m.error.message)):p.resolve(m.result);}if(m.method==='Runtime.exceptionThrown')errors.push(m.params.exceptionDetails.exception?.description||m.params.exceptionDetails.text);};
  const send=(method,params={})=>new Promise((resolve,reject)=>{const n=++id,t=setTimeout(()=>{pending.delete(n);reject(Error('Tiempo agotado: '+method));},20000);pending.set(n,{resolve:r=>{clearTimeout(t);resolve(r);},reject:e=>{clearTimeout(t);reject(e);}});ws.send(JSON.stringify({id:n,method,params}));});
  const evaluate=async code=>{const r=await send('Runtime.evaluate',{expression:'(async()=>{'+code+'})()',returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception?.description||r.exceptionDetails.text);return r.result.value;};
  async function until(code){for(let n=0;n<180;n++){if(await evaluate(code))return;await delay(100);}throw Error('No se cumplió: '+code);}
  const check=(ok,msg)=>{if(!ok)throw Error(msg);console.log('OK: '+msg);};
  async function screenshot(name){const r=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});fs.writeFileSync(path.join(folder,name+'.png'),Buffer.from(r.data,'base64'));}
  await send('Page.enable');await send('Runtime.enable');await send('Network.enable');await send('Network.setCookie',{name:session.cookie,value:session.value,url:base,path:'/',httpOnly:true});await send('Emulation.setDeviceMetricsOverride',{width:1600,height:1100,deviceScaleFactor:1,mobile:false});
  await send('Page.navigate',{url:base+'/Inventario/Existencias'});await until("return document.readyState==='complete'&&!!document.querySelector('[data-stock-filters]');");
  check(await evaluate("return Number(document.querySelector('.iv-stock-summary strong').textContent.replace(/[^0-9]/g,''))==="+control.Cantidad+";"),'El resumen muestra el total comprobado de la carga');
  check(await evaluate("const n=[...document.querySelectorAll('.iv-stock-equation strong')].map(e=>Number(e.textContent.replace(/[^0-9,-]/g,'').replace(',','.')));return n.length===4&&Math.abs(n[0]+n[1]-n[2]-n[3])<0.001&&n[3]==="+control.Cantidad+";"),'Saldo inicial + entradas - salidas da la existencia mostrada');
  check(await evaluate("return document.querySelectorAll('.iv-stock-types tbody tr').length>0;"),'El detalle por tipo de movimiento está disponible');
  check(await evaluate("return document.querySelectorAll('.iv-stock-table tbody tr').length===20;"),'La tabla presenta una página de 20 posiciones');
  check(await evaluate("return ['unidadId','bodegaId','ubicacionId','grupoId','fabricanteId','lote','vence','corte','orden'].every(n=>!!document.querySelector('[name='+n+']'));"),'Los filtros cubren unidad, bodega, ubicación, grupo, fabricante, lote y fechas');
  check(await evaluate("return [...document.querySelectorAll('.iv-stock-filters .search-select')].every(e=>e.getBoundingClientRect().height<60);"),'Los buscadores y sus botones permanecen alineados');
  await evaluate("document.querySelector('[name=bodegaId]').nextElementSibling.querySelector('.search-select-button').click();");await until("return document.getElementById('buscarOpcionesModal').classList.contains('show');");
  check(await evaluate("return document.getElementById('buscarOpcionesTitulo').textContent==='Buscar: Bodega';"),'La selección de bodega abre un buscador con título claro');
  await delay(500);await evaluate("document.querySelector('#buscarOpcionesModal [data-bs-dismiss=modal]').click();");await until("return !document.querySelector('.modal-backdrop');");
  await screenshot('existencias-escritorio');
  await evaluate(`const b=document.querySelector('[name=bodegaId]');b.value=${JSON.stringify(String(session.bodega))};b.dispatchEvent(new Event('change',{bubbles:true}));document.querySelector('[data-stock-filters]').requestSubmit();`);
  await until("return location.search.includes('bodegaId="+session.bodega+"')&&!!document.querySelector('.iv-stock-table');");
  check(await evaluate("const s=document.querySelector('[name=bodegaId]'),nombre=s.selectedOptions[0].textContent.split(' · ').slice(1).join(' · ').trim();return [...document.querySelectorAll('.iv-stock-table tbody tr')].every(r=>r.cells[2].textContent.includes(nombre));"),'Filtrar una bodega actualiza las posiciones visibles');
  check(await evaluate("return [...document.querySelectorAll('.iv-pagination nav a')].every(a=>a.href.includes('bodegaId="+session.bodega+"'))&&document.querySelector('a[data-download]').href.includes('bodegaId="+session.bodega+"');"),'Paginación y exportación conservan los filtros');
  await evaluate("const c=document.querySelector('[name=corte]');c.value='2026-09-15';c.dispatchEvent(new Event('change',{bubbles:true}));document.querySelector('[data-stock-filters]').requestSubmit();");
  await until("return location.search.includes('corte=2026-09-15')&&!!document.querySelector('.iv-stock-table');");
  check(await evaluate("return document.querySelector('[name=desde]').value==='2026-09-01';"),'Un corte anterior ajusta el inicio del rango y la consulta responde');
  await evaluate("document.querySelector('.iv-stock-equation').scrollIntoView();document.querySelector('.iv-stock-types').open=true;");await screenshot('existencias-calculo');await evaluate("scrollTo(0,0);");
  await evaluate("document.documentElement.dataset.bsTheme='dark';");
  check(await evaluate("const e=getComputedStyle(document.querySelector('[name=q]'));return Number(e.backgroundColor.match(/\\d+/g)[0])<100&&Number(e.color.match(/\\d+/g)[0])>150;"),'El formulario conserva contraste en tema oscuro');await screenshot('existencias-oscuro');
  await send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true});await evaluate("document.documentElement.dataset.bsTheme='light';scrollTo(0,0);");await delay(150);
  check(await evaluate("return document.documentElement.scrollWidth<=innerWidth+2;"),'La consulta se adapta al ancho móvil sin desbordar la página');await screenshot('existencias-movil');
  check(await evaluate("return document.querySelector('[data-stock-filters]').getBoundingClientRect().right<=innerWidth;"),'Los controles caben en el formulario móvil');
  await evaluate("document.querySelector('.iv-stock-table tbody td:last-child a').click();");await until("return document.readyState==='complete'&&location.pathname.includes('MovimientosCargados')&&!!document.querySelector('.iv-stock-equation');");
  check(await evaluate("return document.documentElement.scrollWidth<=innerWidth+2;"),'La existencia abre su kardex, también en móvil');await screenshot('kardex-movil');await send('Emulation.setDeviceMetricsOverride',{width:1600,height:1100,deviceScaleFactor:1,mobile:false});await delay(150);await screenshot('kardex-escritorio');
  check(errors.length===0,'Consulta y filtros sin errores JavaScript');
 }finally{if(ws)ws.close();chrome.kill();fs.writeFileSync(path.join(folder,'detener'),'fin');}
})().catch(e=>{console.error(e);process.exitCode=1;});
