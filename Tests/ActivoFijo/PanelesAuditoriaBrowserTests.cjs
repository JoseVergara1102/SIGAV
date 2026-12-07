const fs=require('node:fs');
const path=require('node:path');
const base=process.argv[2]||'http://127.0.0.1:5198';
const user=process.argv[3];
const output=path.resolve('artifacts/paneles-auditoria');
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
 await go('/Cuenta/Login');await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');await until('location.pathname==="/" && document.readyState==="complete"');
 const routes=['/','/Home/Dashboard','/Configuracion/Panel','/TalentoHumano/Panel','/Calidad/Panel','/ActivoFijo/Panel','/ActivoFijo/Sistemas','/ActivoFijo/Mantenimiento','/ActivoFijo/Biomedica','/ActivoFijo/GestionInformacion','/Tickets/Panel','/Tickets/Indicadores'];
 for(const width of [1440,390]){await viewport(width);for(const route of routes){await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Panel sin desbordamiento '+width+'px: '+route);check(await evaluate('!!document.querySelector("main h1")'),'Panel renderiza: '+route);if(route==='/Tickets/Indicadores')await screenshot('indicadores-'+width);if(route==='/Configuracion/Panel')await screenshot('configuracion-'+width);if(route==='/Tickets/Panel')await screenshot('panel-tickets-'+width);}}
 await viewport(1440);await go('/Tickets/Indicadores');check(await evaluate('document.querySelectorAll("#resumenAreas tbody tr").length>=4'),'Comparación presenta áreas autorizadas con y sin actividad');check(await evaluate('!!document.querySelector(".insight-columns") && document.querySelectorAll(".insight-sla").length>=4'),'Gráficas de tendencia y plazos por área disponibles');await evaluate('document.getElementById("graficasServicio").scrollIntoView()');await screenshot('graficas-servicio');
 const area=await evaluate('Array.from(document.querySelector("select[name=areaId]").options).find(o=>o.textContent==="Sistemas").value');await evaluate('document.querySelector("select[name=areaId]").value='+JSON.stringify(area)+';document.querySelector("form.ops-filter").requestSubmit()');await until('location.search.includes("areaId='+area+'") && document.readyState==="complete"');check(await evaluate('document.querySelectorAll("#resumenAreas tbody tr").length===1 && document.querySelector("#resumenAreas").textContent.includes("Sistemas")'),'Filtro por área actualiza cifras y gráficas');await screenshot('indicadores-sistemas');
 const link=await evaluate('document.querySelector("#resumenAreas tbody a").getAttribute("href")');await go(link);check(await evaluate('document.querySelector("h1").textContent==="Casos de auditoría"'),'Indicador permite consultar casos que lo respaldan');await screenshot('casos-auditoria');
 await go('/Tickets/Indicadores');await evaluate('document.documentElement.dataset.bsTheme="dark"');await screenshot('indicadores-oscuro');check(errors.length===0,'Paneles e indicadores sin errores JavaScript');ws.close();console.log('RESULTADO: paneles institucionales, gráficos y filtros aprobados en escritorio y móvil.');
})().catch(e=>{console.error(e);process.exit(1);});
