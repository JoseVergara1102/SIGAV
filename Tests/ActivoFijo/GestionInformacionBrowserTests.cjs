const fs=require('node:fs');
const path=require('node:path');
const base=process.argv[2]||'http://127.0.0.1:5198';
const user=process.argv[3];
const output=path.resolve('artifacts/gestion-informacion');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 fs.mkdirSync(output,{recursive:true});
 const targets=await(await fetch('http://127.0.0.1:9246/json/list')).json();
 const ws=new WebSocket(targets.find(t=>t.type==='page').webSocketDebuggerUrl);
 await new Promise((resolve,reject)=>{ws.onopen=resolve;ws.onerror=reject;});
 let id=0;const pending=new Map();const errors=[];
 ws.onmessage=({data})=>{const msg=JSON.parse(data);if(msg.id){const p=pending.get(msg.id);if(p){pending.delete(msg.id);msg.error?p.reject(new Error(msg.error.message)):p.resolve(msg.result);}}if(msg.method==='Runtime.exceptionThrown')errors.push(msg.params.exceptionDetails.text);};
 const send=(method,params={})=>new Promise((resolve,reject)=>{const key=++id;pending.set(key,{resolve,reject});ws.send(JSON.stringify({id:key,method,params}));});
 const evaluate=async expression=>{const r=await send('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw new Error(r.exceptionDetails.text);return r.result.value;};
 const check=(value,message)=>{if(!value)throw new Error(message);console.log('OK: '+message);};
 async function until(expression){for(let i=0;i<100;i++){if(await evaluate(expression))return;await sleep(100);}throw new Error('Tiempo agotado: '+expression);}
 async function go(route){await send('Page.navigate',{url:base+route});await until('document.readyState==="complete" && location.pathname==='+JSON.stringify(new URL(route,base).pathname));await sleep(100);}
 async function viewport(width){await send('Emulation.setDeviceMetricsOverride',{width,height:1000,deviceScaleFactor:1,mobile:width<500});await sleep(200);}
 async function screenshot(name){const r=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});fs.writeFileSync(path.join(output,name+'.png'),Buffer.from(r.data,'base64'));}
 await send('Page.enable');await send('Runtime.enable');await send('Network.clearBrowserCookies');await viewport(1440);
 await go('/Cuenta/Login');await evaluate('document.querySelector("input[name=usuario]").value='+JSON.stringify(user)+';document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');
 await until('location.pathname==="/" && document.readyState==="complete"');
 const root='/ActivoFijo/GestionInformacion';
 await go(root);check(await evaluate('document.querySelectorAll(".gi-process").length===8'),'Centro presenta los ocho procedimientos');await screenshot('centro-escritorio');
 for(const width of [1440,390]){
  await viewport(width);
  for(const route of [root,root+'/Registros',root+'/Agenda?proceso=Respaldos',root+'/Procedimiento?proceso=Plataformas',root+'/Registrar?proceso=Respaldos']){
   await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento '+width+'px: '+route);
   if(route===root)await screenshot('centro-'+width);
   if(route.includes('/Agenda'))await screenshot('calendario-'+width);
  }
 }
 await viewport(1440);await go(root+'/Agenda?proceso=Respaldos');
 const href=await evaluate('document.querySelector(".maintenance-add").getAttribute("href")');const date=new URL(href,base).searchParams.get('fecha');await go(href);
 check(await evaluate('document.querySelector("input[name=Limite]").value==='+JSON.stringify(date)),'Programar desde el calendario conserva la fecha seleccionada');
 check(await evaluate('document.getElementsByName("Datos[resultadoCopia]").length===1'),'Formulario de respaldo incluye el resultado de la copia');await screenshot('formulario-respaldo');
 await go(root+'/Registrar?proceso=Plataformas');check(await evaluate('document.getElementsByName("Datos[rrhh]").length===1'),'Formulario de cuentas incorpora notificación de RRHH');await screenshot('formulario-cuentas');
 await go(root+'/Registros');const registro=await evaluate('document.querySelector("table tbody a").getAttribute("href")');await go(registro);check(await evaluate('document.querySelectorAll(".gi-timeline li").length>=5'),'Historial presenta las etapas y evidencia');await screenshot('registro-trazabilidad');
 await go(root);await evaluate('document.documentElement.dataset.bsTheme="dark"');await screenshot('centro-oscuro');check(errors.length===0,'Sin errores JavaScript en los flujos de Gestión de la Información');
 ws.close();console.log('RESULTADO: escritorio, móvil, calendario, formularios y trazabilidad aprobados.');
})().catch(e=>{console.error(e);process.exit(1);});
