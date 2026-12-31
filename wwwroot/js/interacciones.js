(()=>{
 'use strict';
 if(!document.body.classList.contains('admin-app'))return;
 const main=document.getElementById('mainContent');if(!main)return;
 const reduced=window.matchMedia('(prefers-reduced-motion: reduce)');
 const behavior=()=>reduced.matches?'instant':'smooth';
 const top=document.createElement('button');top.type='button';top.className='btn ui-back-top';top.textContent='↑';top.title='Volver arriba';top.setAttribute('aria-label','Volver al inicio del contenido');top.hidden=true;
 top.addEventListener('click',()=>{window.scrollTo({top:0,behavior:behavior()});main.focus({preventScroll:true});});document.body.append(top);
 let scheduled=false;window.addEventListener('scroll',()=>{if(scheduled)return;scheduled=true;requestAnimationFrame(()=>{top.hidden=window.scrollY<500;scheduled=false;});},{passive:true});top.hidden=window.scrollY<500;
 for(const form of main.querySelectorAll('form')){
  if(form.hasAttribute("data-sin-indice"))continue;
  const sections=Array.from(form.querySelectorAll('fieldset')).filter(s=>s.querySelector('legend'));if(sections.length<3)continue;
  const nav=document.createElement('nav');nav.className='ui-form-nav';nav.setAttribute('aria-label','Secciones del formulario');const title=document.createElement('span');title.textContent='IR A UNA SECCIÓN';nav.append(title);const buttons=new Map();
  for(const section of sections){const legend=section.querySelector('legend');section.classList.add('ui-section-target');legend.tabIndex=-1;const button=document.createElement('button');button.type='button';button.textContent=legend.textContent.trim();button.addEventListener('click',()=>{section.scrollIntoView({behavior:behavior(),block:'start'});legend.focus({preventScroll:true});});nav.append(button);buttons.set(section,button);}
  form.before(nav);form.addEventListener('focusin',event=>{const current=event.target.closest('fieldset');for(const [section,button]of buttons){if(section===current)button.setAttribute('aria-current','true');else button.removeAttribute('aria-current');}});
 }
 document.addEventListener('invalid',event=>{if(main.contains(event.target))event.target.classList.add('ui-invalid');},true);
 for(const name of ['input','change'])document.addEventListener(name,event=>{if(event.target.classList?.contains('ui-invalid')&&event.target.validity?.valid)event.target.classList.remove('ui-invalid');});
 document.addEventListener('reset',event=>{event.target.querySelectorAll('.ui-invalid').forEach(el=>el.classList.remove('ui-invalid'));});
 const notice=document.createElement('div');notice.className='ui-notice';notice.hidden=true;const message=document.createElement('p');message.setAttribute('role','status');message.setAttribute('aria-live','polite');const close=document.createElement('button');close.type='button';close.className='icon-button';close.textContent='×';close.setAttribute('aria-label','Cerrar aviso');close.addEventListener('click',()=>{notice.hidden=true;});notice.append(message,close);document.body.append(notice);let timer;
 document.addEventListener('submit',event=>{const form=event.target,button=event.submitter;if(!main.contains(form))return;const action=new URL(button?.getAttribute('formaction')||form.action||location.href,location.href);const download=button?.hasAttribute('data-download')||form.hasAttribute('data-download')||/[\u002f](?:Exportar(?:Cursos)?|Plantilla|Descargar(?:Documento)?)(?:[\u002f]|$)/i.test(action.pathname);if(!download)return;setTimeout(()=>{if(event.defaultPrevented)return;clearTimeout(timer);notice.hidden=false;message.textContent='Solicitud de descarga enviada. Puedes continuar seleccionando otros informes.';timer=setTimeout(()=>{notice.hidden=true;},6500);},0);});
})();