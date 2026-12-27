// Usa la vista real exportada por IntegracionMesaTests; las respuestas de búsqueda son fixtures de esa prueba.
const fs=require('node:fs'),path=require('node:path'),http=require('node:http'),{spawn}=require('node:child_process');
const carpeta=path.resolve('artifacts/integracion-mesa-ui'),delay=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const server=http.createServer((req,res)=>{if(req.url!=='/'){res.writeHead(404);res.end();return;}res.setHeader('content-type','text/html; charset=utf-8');res.end(fs.readFileSync(path.join(carpeta,'equipo.html')));});
 await new Promise((r,j)=>{server.on('error',j);server.listen(0,'127.0.0.1',r);});
 const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-debugging-address=127.0.0.1','--remote-debugging-port=9247','--user-data-dir='+path.join(carpeta,'perfil-'+Date.now()),'about:blank'],{windowsHide:true,stdio:'ignore'});
 let ws;
 try{
  let page;for(let n=0;n<60;n++){try{page=(await(await fetch('http://127.0.0.1:9247/json/list')).json()).find(p=>p.type==='page');if(page)break;}catch{}await delay(100);}if(!page)throw Error('Chrome no disponible');
  ws=new WebSocket(page.webSocketDebuggerUrl);await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});let id=0;const pendientes=new Map(),errores=[];
  ws.onmessage=({data})=>{const m=JSON.parse(data);if(m.id){const p=pendientes.get(m.id);pendientes.delete(m.id);if(p)m.error?p.j(Error(m.error.message)):p.r(m.result);}if(m.method==='Runtime.exceptionThrown')errores.push(m.params.exceptionDetails.text);};
  const enviar=(method,params={})=>new Promise((r,j)=>{const n=++id;pendientes.set(n,{r,j});ws.send(JSON.stringify({id:n,method,params}));});
  const evaluar=async code=>{const r=await enviar('Runtime.evaluate',{expression:'(async()=>{'+code+'})()',returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception?.description||r.exceptionDetails.text);return r.result.value;};
  async function esperar(code){for(let n=0;n<80;n++){if(await evaluar(code))return;await delay(100);}throw Error('No se cumplió: '+code);}
  function check(ok,texto){if(!ok)throw Error(texto);console.log('OK: '+texto);}
  await enviar('Page.enable');await enviar('Runtime.enable');await enviar('Page.navigate',{url:'http://127.0.0.1:'+server.address().port+'/'});
  await esperar("return !!document.querySelector('[data-equipo-buscar]');");
  check(await evaluar("return document.querySelector('[data-equipo-enviar]').disabled;"),'No permite vincular sin seleccionar un activo');
  await evaluar("const e=document.querySelector('[data-equipo-buscar]');e.value='PR';e.dispatchEvent(new Event('input')); ");
  await esperar("return document.querySelector('[data-equipo-resultados]').options.length===2;");
  check(await evaluar("return document.querySelector('[data-equipo-enviar]').disabled;"),'Una búsqueda por sí sola no selecciona el activo');
  await evaluar("const e=document.querySelector('[data-equipo-resultados]');e.selectedIndex=1;e.dispatchEvent(new Event('change')); ");
  await esperar("return !document.querySelector('[data-equipo-enviar]').disabled;");
  check(await evaluar("return document.querySelector('[data-equipo-ordenes]').options.length===1&&!document.querySelector('[data-equipo-ordenes]').disabled;"),'Sin orden previa permite vincular solo el activo');
  await evaluar("const e=document.querySelector('[data-equipo-buscar]');e.value='OT';e.dispatchEvent(new Event('input'));await new Promise(r=>setTimeout(r,280));e.value='';e.dispatchEvent(new Event('input'));await new Promise(r=>setTimeout(r,250));");
  check(await evaluar("return document.querySelector('[data-equipo-resultados]').options.length===1&&document.querySelector('[data-equipo-enviar]').disabled;"),'Ignora resultados tardíos después de limpiar la búsqueda');
  check(await evaluar("return [...document.querySelectorAll('label[for]')].every(l=>document.getElementById(l.htmlFor))&&!!document.querySelector('[aria-live=polite]');"),'Los campos tienen etiquetas y avisos de consulta accesibles');
  check(errores.length===0,'Integración de activos sin errores JavaScript');
 }finally{if(ws)ws.close();chrome.kill();server.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
