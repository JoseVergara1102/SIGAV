(()=>{
 'use strict';
 let busy=false;
 const VISIBLES=matchMedia('(max-width:640px)').matches?1:3,bandeja=document.querySelector('[data-avisos-atrasados]');
 // El recordatorio sale en cada inicio de sesión, parpadea durante un minuto y se retira hasta el siguiente ingreso.
 // El minuto se cuenta desde la primera vez que se ve y continúa aunque se cambie de página.
 const DURACION=60000,CLAVE_INGRESO='sigav.avisos.ingreso.'+(document.querySelector('meta[name="sigav-user"]')?.content||'');
 const restante=()=>{
  const ingreso=bandeja.dataset.ingreso||'';
  try{
   const previo=JSON.parse(localStorage.getItem(CLAVE_INGRESO)||'null');
   if(previo&&previo.ingreso===ingreso)return Math.min(DURACION,previo.fin-Date.now());
   localStorage.setItem(CLAVE_INGRESO,JSON.stringify({ingreso,fin:Date.now()+DURACION}));
  }catch{/* Sin almacenamiento, el minuto se cuenta en esta página. */}
  return DURACION;
 };
 if(bandeja){
  const queda=restante();
  if(queda>0){bandeja.hidden=false;setTimeout(()=>{bandeja.hidden=true;},queda);}
  bandeja.querySelector('[data-avisos-cerrar]').addEventListener('click',()=>{bandeja.hidden=true;try{localStorage.setItem(CLAVE_INGRESO,JSON.stringify({ingreso:bandeja.dataset.ingreso||'',fin:0}));}catch{/* Solo se oculta en esta página. */}});
 }
 const mostrar=()=>{
  const total=Number(bandeja.dataset.total),filas=[...bandeja.querySelectorAll('[data-clave]')];filas.forEach((f,i)=>f.hidden=i>=VISIBLES);
  bandeja.querySelector('[data-avisos-total]').textContent=total;
  const mas=bandeja.querySelector('[data-avisos-mas]'),resto=total-Math.min(VISIBLES,filas.length);mas.hidden=resto<=0;mas.querySelector('span').textContent=resto;
  if(filas.length===0)bandeja.hidden=true;
 };
 if(bandeja)mostrar();
 // Retira un aviso del recordatorio y muestra el siguiente.
 const retirar=clave=>{
  const fila=[...(bandeja?.querySelectorAll('[data-clave]')||[])].find(a=>a.dataset.clave===clave);if(!fila)return;
  fila.remove();bandeja.dataset.total=Math.max(0,Number(bandeja.dataset.total)-1);mostrar();
 };
 const punto=total=>{const dot=document.querySelector('[data-notification-dot]');if(dot)dot.hidden=total===0;};
 // El servidor marca la lectura al abrir; aquí se actualiza la pantalla que queda atrás (otra pestaña o botón Atrás).
 const abierta=event=>{
  const enlace=event.target.closest?.('[data-notification-open]');if(!enlace||event.type==='auxclick'&&event.button!==1)return;
  const clave=enlace.closest('[data-clave]').dataset.clave;
  setTimeout(()=>{
   retirar(clave);const panel=document.querySelector('[data-notifications]'),estado=panel?.querySelector('[data-pending-total]');if(!estado)return;
   panel.querySelectorAll('[data-clave]').forEach(a=>{if(a.dataset.clave===clave)a.remove();});
   const total=Math.max(0,Number(estado.dataset.pendingTotal)-1);estado.dataset.pendingTotal=total;const cuenta=estado.querySelector('.badge');if(cuenta)cuenta.textContent=total;punto(total);
  },0);
 };
 document.addEventListener('click',abierta);document.addEventListener('auxclick',abierta);
 document.addEventListener('submit',async event=>{
  const form=event.target;if(!form.matches('[data-notification-read]'))return;event.preventDefault();if(busy)return;
  const panel=document.querySelector('[data-notifications]'),origen=form.closest('[data-notifications],[data-avisos-atrasados]'),button=event.submitter||form.querySelector('button'),error=origen.querySelector('[data-notification-error]');
  busy=true;button.disabled=true;button.setAttribute('aria-busy','true');error.hidden=true;
  try{
   const clave=form.elements.clave.value,response=await fetch(form.action,{method:'POST',body:new FormData(form),headers:{'X-Requested-With':'XMLHttpRequest',Accept:'text/html'},credentials:'same-origin'});
   if(!response.ok||response.redirected)throw Error();
   const html=await response.text(),template=document.createElement('template');template.innerHTML=html;
   const state=template.content.querySelector('[data-pending-total]');if(!state)throw Error();
   const total=Number(state.dataset.pendingTotal);panel.replaceChildren(template.content);punto(total);retirar(clave);
   const focus=(origen.hidden?document.getElementById('mainContent'):origen.querySelector('button,a'));if(focus)focus.focus();else{origen.setAttribute('tabindex','-1');origen.focus();}
  }catch{
   error.textContent='No se pudo marcar como leída. Intenta nuevamente.';error.hidden=false;button.disabled=false;button.removeAttribute('aria-busy');
  }finally{busy=false;}
 });
})();
