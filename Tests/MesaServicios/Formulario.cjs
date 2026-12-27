// Ejecutar con MesaServiciosTests . --visual. Solo consulta el formulario; no radica casos.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const folder=path.resolve('artifacts/mesa-servicios-ui'),session=JSON.parse(fs.readFileSync(path.join(folder,'sesion.json'),'utf8'));
const base='http://127.0.0.1:5231',delay=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-debugging-address=127.0.0.1','--remote-debugging-port=9243','--user-data-dir='+path.join(folder,'perfil-'+Date.now()),'about:blank'],{windowsHide:true,stdio:'ignore'});
 let ws;
 try{
  let page;for(let i=0;i<60;i++){try{page=(await(await fetch('http://127.0.0.1:9243/json/list')).json()).find(p=>p.type==='page');if(page)break;}catch{}await delay(100);}
  if(!page)throw Error('No se pudo abrir Chrome para comprobar el formulario.');
  ws=new WebSocket(page.webSocketDebuggerUrl);await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});
  let id=0;const pending=new Map(),errors=[];
  ws.onmessage=({data})=>{const m=JSON.parse(data);if(m.id){const p=pending.get(m.id);pending.delete(m.id);if(p)m.error?p.reject(Error(m.error.message)):p.resolve(m.result);}if(m.method==='Runtime.exceptionThrown')errors.push(m.params.exceptionDetails.exception?.description||m.params.exceptionDetails.text);};
  const send=(method,params={})=>new Promise((resolve,reject)=>{const n=++id,timer=setTimeout(()=>{pending.delete(n);reject(Error('Tiempo agotado: '+method));},20000);pending.set(n,{resolve:r=>{clearTimeout(timer);resolve(r);},reject:e=>{clearTimeout(timer);reject(e);}});ws.send(JSON.stringify({id:n,method,params}));});
  const evaluate=async code=>{const r=await send('Runtime.evaluate',{expression:'(async()=>{'+code+'})()',returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception?.description||r.exceptionDetails.text);return r.result.value;};
  async function until(code){for(let i=0;i<150;i++){if(await evaluate(code))return;await delay(100);}throw Error('No se cumplió: '+code);}
  const check=(ok,msg)=>{if(!ok)throw Error(msg);console.log('OK: '+msg);};
  async function change(name,value){await evaluate(`const e=document.querySelector('[name="Entrada.${name}"]');${typeof value==='boolean'?`e.checked=${value}`:`e.value=${JSON.stringify(String(value))}`};e.dispatchEvent(new Event('change',{bubbles:true}));`);}
  await send('Page.enable');await send('Runtime.enable');await send('Network.enable');
  await send('Network.setCookie',{name:session.cookie,value:session.value,url:base,path:'/',httpOnly:true});
  await send('Emulation.setDeviceMetricsOverride',{width:1440,height:1100,deviceScaleFactor:1,mobile:false});
  await send('Page.navigate',{url:base+'/Tickets/Casos/Registrar'});
  await until("return document.readyState==='complete'&&!!document.querySelector('[data-ticket-evaluacion]');");
  check(await evaluate("return document.querySelector('[name=\"Entrada.PrioridadId\"]').type==='hidden'&&document.querySelector('[name=\"Entrada.Urgencia\"]').type==='hidden'&&document.querySelector('[data-service-result=urgencia]').textContent==='Por calcular';"),'Urgencia y prioridad se calculan sin selección manual');
  await change('AreaId',session.area);await change('CategoriaId',session.categoria);await change('Impacto',1);await change('SituacionServicio',1);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Baja'&&document.querySelector('[data-service-result=respuesta]').textContent==='5 min';");
  check(await evaluate("return document.querySelector('[data-service-result=respuestaFecha]').textContent.startsWith('Hasta ')&&document.querySelector('[data-service-result=resolucionFecha]').textContent.startsWith('Hasta ');"),'La estimación usa el acuerdo del servicio y muestra vencimientos');
  await change('SituacionServicio',3);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Alta';");
  check(await evaluate("return document.querySelector('[data-ticket-evaluacion]').textContent.includes('Servicio detenido sin alternativa');"),'Detener el servicio eleva la urgencia y explica el motivo');
  await change('AlternativaDisponible',true);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Media';");
  check(true,'Una alternativa disponible actualiza la urgencia automáticamente');
  await change('RiesgoAsistencial',true);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Alta'&&document.querySelector('[data-ticket-evaluacion]').textContent.includes('seguridad del paciente');");
  check(await evaluate("return document.querySelector('[data-ticket-evaluacion]').textContent.includes('mayor nivel');"),'El riesgo eleva automáticamente la prioridad a su máximo');
  await change('RiesgoAsistencial',false);await change('SituacionServicio',1);await change('Impacto',1);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Baja'&&document.querySelector('[data-service-result=respuesta]').textContent==='5 min';");
  check(true,'Los cambios rápidos conservan únicamente el último cálculo');
  await send('Network.setBlockedURLs',{urls:['*Tickets/Casos/Evaluar*']});await change('SituacionServicio',2);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='No disponible';");
  check(await evaluate("return document.querySelector('[name=\"Entrada.PrioridadId\"]').value==='0'&&document.querySelector('[data-ticket-evaluacion]').classList.contains('text-danger');"),'Si falla la consulta se retira la estimación anterior');
  await send('Network.setBlockedURLs',{urls:[]});await change('SituacionServicio',1);
  await until("return document.querySelector('[data-service-result=urgencia]').textContent==='Baja';");
  await evaluate("document.querySelector('[name=\"Entrada.Titulo\"]').value='Solicitud de prueba de cálculo automático';document.querySelector('.ops-service-estimate').scrollIntoView({block:'center'});");
  await delay(100);let shot=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});fs.writeFileSync(path.join(folder,'calculo-automatico-escritorio.png'),Buffer.from(shot.data,'base64'));
  await send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true});
  await evaluate("document.querySelector('.ops-service-estimate').scrollIntoView({block:'center'});");await delay(150);
  check(await evaluate("const r=document.querySelector('.ops-service-estimate').getBoundingClientRect();return r.left>=0&&r.right<=innerWidth&&document.documentElement.scrollWidth<=innerWidth+2;"),'El resumen automático se adapta al ancho móvil');
  shot=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});fs.writeFileSync(path.join(folder,'calculo-automatico-movil.png'),Buffer.from(shot.data,'base64'));
  await change('AreaId','');
  check(await evaluate("return [...document.querySelectorAll('.ops-service-results output')].every(e=>e.textContent==='Por calcular')&&document.querySelector('[data-service-result=respuestaFecha]').textContent==='';"),'Limpiar el área retira los resultados que ya no corresponden');
  check(errors.length===0,'Formulario automático sin errores JavaScript');
 }finally{if(ws)ws.close();chrome.kill();fs.writeFileSync(path.join(folder,'detener'),'fin');}
})().catch(e=>{console.error(e);process.exitCode=1;});
