(()=>{
 'use strict';
 let busy=false;
 document.addEventListener('submit',async event=>{
  const form=event.target;if(!form.matches('[data-notification-read]'))return;event.preventDefault();if(busy)return;
  const panel=form.closest('[data-notifications]'),button=event.submitter||form.querySelector('button'),error=panel.querySelector('[data-notification-error]');
  busy=true;button.disabled=true;button.setAttribute('aria-busy','true');error.hidden=true;
  try{
   const response=await fetch(form.action,{method:'POST',body:new FormData(form),headers:{'X-Requested-With':'XMLHttpRequest',Accept:'text/html'},credentials:'same-origin'});
   if(!response.ok||response.redirected)throw Error();
   const html=await response.text(),template=document.createElement('template');template.innerHTML=html;
   const state=template.content.querySelector('[data-pending-total]');if(!state)throw Error();
   const total=Number(state.dataset.pendingTotal);panel.replaceChildren(template.content);const dot=document.querySelector('[data-notification-dot]');if(dot)dot.hidden=total===0;
   const focus=panel.querySelector('button,a');if(focus)focus.focus();else{panel.setAttribute('tabindex','-1');panel.focus();}
  }catch{
   error.textContent='No se pudo marcar como leída. Intenta nuevamente.';error.hidden=false;button.disabled=false;button.removeAttribute('aria-busy');
  }finally{busy=false;}
 });
})();