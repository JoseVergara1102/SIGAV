const fs=require('node:fs');
const path=require('node:path');
const base=process.argv[2]||'http://127.0.0.1:5198';
const cdp=process.argv[3]||'http://127.0.0.1:9257';
const output=path.resolve(process.argv[4]||'artifacts/sistema-sp/visual');
const sleep=ms=>new Promise(resolve=>setTimeout(resolve,ms));
(async()=>{
 fs.mkdirSync(output,{recursive:true});
 const targets=await(await fetch(cdp+'/json/list')).json();const target=targets.find(t=>t.type==='page');
 const ws=new WebSocket(target.webSocketDebuggerUrl);await new Promise((resolve,reject)=>{ws.onopen=resolve;ws.onerror=reject;});
 let id=0;const pending=new Map();const errors=[];
 ws.onmessage=({data})=>{const msg=JSON.parse(data);if(msg.id){const p=pending.get(msg.id);if(p){pending.delete(msg.id);msg.error?p.reject(new Error(msg.error.message)):p.resolve(msg.result);}}if(msg.method==='Runtime.exceptionThrown')errors.push(msg.params.exceptionDetails.text);};
 const send=(method,params={})=>new Promise((resolve,reject)=>{const n=++id;pending.set(n,{resolve,reject});ws.send(JSON.stringify({id:n,method,params}));});
 const evaluate=async expression=>{const r=await send('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw new Error(JSON.stringify(r.exceptionDetails));return r.result.value;};
 const check=(ok,message)=>{if(!ok)throw new Error(message);console.log('OK: '+message);};
 async function until(expression){for(let i=0;i<100;i++){if(await evaluate(expression))return;await sleep(100);}throw new Error('Tiempo agotado: '+expression);}
 async function go(url){await send('Page.navigate',{url:base+url});await until('document.readyState==="complete"&&location.pathname==='+JSON.stringify(new URL(url,base).pathname));await sleep(200);}
 async function screenshot(name){const result=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});fs.writeFileSync(path.join(output,name+'.png'),Buffer.from(result.data,'base64'));}
 await send('Page.enable');await send('Runtime.enable');await send('Network.clearBrowserCookies');await send('Emulation.setDeviceMetricsOverride',{width:1440,height:1000,deviceScaleFactor:1,mobile:false});
 await go('/Cuenta/Login');await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector(".login-form-panel form").requestSubmit();true');await until('location.pathname==="/"&&document.readyState==="complete"');
 await go('/ActivoFijo/Catalogos?tamano=15');
 check(await evaluate('document.querySelectorAll(".catalogo-grupos a").length===3'),'Tres grupos de catálogos separados');
 check(await evaluate('document.querySelectorAll(".catalogo-contenido tbody tr").length<=15'),'Paginación real de quince registros');
 check(await evaluate('!!document.querySelector(".catalogo-grupos [aria-current=page]")'),'Grupo actual identificado para accesibilidad');
 await screenshot('catalogos-escritorio');
 await go('/ActivoFijo/BackupsNas/Registrar');
 check(await evaluate('!!document.querySelector("[data-backup-origen]")&&!document.querySelector("input[name=Origen]")'),'Control diario selecciona un origen configurado');
 await evaluate('const s=document.querySelector("[data-backup-origen]");const o=Array.from(s.options).find(o=>o.textContent.includes("Servidor para interfaz"));if(!o)throw new Error("Falta el origen de prueba para la interfaz");s.value=o.value;s.dispatchEvent(new Event("change",{bubbles:true}));true');
 check(await evaluate('document.querySelector("input[name=Nas]").value==="NAS de pruebas"&&document.querySelector("input[name=Ruta]").value==="/nas/interfaz"&&document.querySelector("input[name=RutaNube]").value==="nube/interfaz"'),'Seleccionar origen completa rutas sin volver a escribirlas');
 await evaluate('const f=document.querySelector("[data-backup-control]");f.elements.Realizada.value="true";f.elements.ExisteCopia.value="true";f.querySelector("input[type=checkbox][name=EstadoVerificado]").click();f.elements.ResultadoVerificacion.value="Estado completo e íntegro";f.querySelector("input[type=checkbox][name=EnNas]").checked=true;f.querySelector("input[type=checkbox][name=EnNube]").checked=true;true');
 check(await evaluate('!document.querySelector("[data-backup-panel=verificacion]").hidden&&document.querySelector("input[name=Verificada]").value!==""&&document.querySelector("[data-backup-panel=prueba]").hidden'),'Verificación y prueba se controlan por separado');
 await screenshot('backup-formulario');
 await evaluate('document.querySelector("[data-backup-control]").requestSubmit();true');await until('location.pathname==="/ActivoFijo/BackupsNas"&&document.readyState==="complete"');
 check(await evaluate('document.body.textContent.includes("Control diario guardado")&&document.body.textContent.includes("Servidor para interfaz")'),'Control guardado desde el formulario real');
 check(await evaluate('document.querySelectorAll(".backup-tabla tbody tr").length<=15'),'Lista diaria muestra hasta quince registros');await screenshot('backup-diario');
 await go('/ActivoFijo/Catalogos?seccion=proveedores');check(await evaluate('document.querySelector(".catalogo-contenido h2").textContent==="Proveedores"'),'Cambio de grupo muestra proveedores');
 await go('/ActivoFijo/Catalogos?seccion=ubicaciones');check(await evaluate('!!document.querySelector("select[name=DependenciaId]")'),'Ubicaciones conserva selector de dependencia');
 for(const route of ['/TalentoHumano/Catalogos/Cargos','/Configuracion/Roles','/Configuracion/MesaServicio','/ActivoFijo/Mantenimientos']){
  await go(route);check(await evaluate('!document.body.textContent.includes("InvalidOperationException")&&!!document.querySelector("h1")'),'Pantalla compacta funcional: '+route);
 }
 await go('/Configuracion/MesaServicio');check(await evaluate('document.querySelectorAll(".catalogo-grupos [role=tab]").length>=3'),'Configuración dividida en secciones');
 await evaluate('document.querySelectorAll(".catalogo-grupos [role=tab]")[1].click();true');check(await evaluate('document.querySelectorAll("[data-secciones]>[role=tabpanel]:not([hidden])").length===1'),'Solo una sección administrativa visible');
 await evaluate('document.querySelectorAll(".catalogo-grupos [role=tab]")[1].dispatchEvent(new KeyboardEvent("keydown",{key:"ArrowRight",bubbles:true}));true');check(await evaluate('document.querySelectorAll(".catalogo-grupos [role=tab]")[2].getAttribute("aria-selected")==="true"'),'Pestañas admiten navegación con teclado');
 await screenshot('configuracion-secciones');
 // Datos de interfaz sintéticos: comprueba el comportamiento común sin crear registros de negocio.
 await go('/Configuracion/Roles');
 await evaluate('document.getElementById("mainContent").innerHTML=`<h1>Registros de prueba</h1><div class="table-responsive"><table class="table"><thead><tr><th>Nombre</th><th>Estado</th></tr></thead><tbody>${Array.from({length:25},(_,i)=>`<tr><td>Nombre ${String(i).padStart(2,"0")}</td><td>Áctivo</td></tr>`).join("")}</tbody></table></div>`;const s=document.createElement("script");s.src="/js/listados-compactos.js?prueba="+Date.now();document.body.append(s);true');
 await until('!!document.querySelector(".listado-herramientas")');check(await evaluate('document.querySelectorAll("tbody tr:not([hidden])").length===15'),'Listados generales muestran quince filas');
 await evaluate('document.querySelector(".listado-paginacion button:last-child").click();true');check(await evaluate('document.querySelector("tbody tr:not([hidden])").textContent.includes("Nombre 15")'),'Navegación de página conserva los registros');
 await evaluate('const q=document.querySelector(".listado-busqueda input");q.value="nombre 24";q.dispatchEvent(new Event("input"));true');check(await evaluate('document.querySelectorAll("tbody tr:not([hidden])").length===1&&document.querySelector("tbody tr:not([hidden])").textContent.includes("24")'),'Búsqueda reduce resultados y reinicia página');
 await evaluate('document.querySelector(".listado-busqueda input").value="sin coincidencia";document.querySelector(".listado-busqueda input").dispatchEvent(new Event("input"));true');check(await evaluate('!document.querySelector(".listado-sin-coincidencias").hidden'),'Búsqueda vacía muestra un mensaje claro');
 for(const width of [1440,390]){
  await send('Emulation.setDeviceMetricsOverride',{width,height:width===390?844:1000,deviceScaleFactor:1,mobile:width===390});
  for(const route of ['/ActivoFijo/Catalogos?tamano=15','/TalentoHumano/Catalogos/Cargos','/Configuracion/MesaServicio','/ActivoFijo/Mantenimientos','/ActivoFijo/BackupsNas','/ActivoFijo/BackupsNas/Registrar','/ActivoFijo/BackupsNas/Origenes']){await go(route);check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'),'Sin desbordamiento horizontal: '+width+' '+route);}
  await go('/ActivoFijo/Catalogos?tamano=15');await screenshot('catalogos-'+width);
 }
 check(errors.length===0,'Sin errores JavaScript');await send('Browser.close');ws.close();console.log('RESULTADO: catálogos, secciones y listados compactos aprobados en escritorio y móvil.');
})().catch(error=>{console.error(error);process.exit(1);});
