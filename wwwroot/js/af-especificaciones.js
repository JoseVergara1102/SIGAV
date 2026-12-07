(()=>{
 'use strict';
 const modal=document.getElementById('afEspecificacionesModal');if(!modal||!window.bootstrap)return;
 const ui=bootstrap.Modal.getOrCreateInstance(modal),query=document.getElementById('afEspecificacionesBuscar'),list=document.getElementById('afEspecificacionesResultados'),state=document.getElementById('afEspecificacionesEstado'),use=document.getElementById('afEspecificacionesUsar');
 const normalize=s=>s.normalize('NFD').replace(/[̀-ͯ]/g,'').toLocaleLowerCase('es');
 let input,opener,values=[];
 function choose(value){if(!input||input.disabled||input.readOnly)return;input.value=value;input.dispatchEvent(new Event('input',{bubbles:true}));input.dispatchEvent(new Event('change',{bubbles:true}));ui.hide();}
 function render(){
  const text=query.value.trim(),terms=normalize(text).split(/ +/).filter(Boolean),filtered=values.filter(v=>terms.every(t=>normalize(v).includes(t)));
  list.replaceChildren();
  for(const value of filtered){const button=document.createElement('button');button.type='button';button.className='list-group-item list-group-item-action';button.textContent=value;button.addEventListener('click',()=>choose(value));list.append(button);}
  state.textContent=filtered.length?filtered.length+' opciones disponibles':'Sin coincidencias. Puedes usar el valor que escribiste.';
  use.hidden=!text||values.includes(text);use.textContent='Usar: '+text;
 }
 document.addEventListener('click',event=>{
  const button=event.target.closest('[data-technical-search]');if(!button)return;
  const target=document.getElementById(button.dataset.technicalSearch);if(!target||target.disabled||target.readOnly)return;
  input=target;opener=button;values=Array.from(input.list?.options||[],o=>o.value);
  if(input.value&&!values.includes(input.value))values.unshift(input.value);
  const labels={SistemaOperativo:'sistema operativo',TipoAlmacenamiento:'tipo de almacenamiento',Procesador:'procesador',Ip:'dirección IP'};
  document.getElementById('afEspecificacionesTitulo').textContent='Buscar '+(labels[input.id]||'especificación');
  query.maxLength=input.maxLength>0?input.maxLength:150;query.value='';render();ui.show(button);
 });
 query.addEventListener('input',render);query.addEventListener('keydown',event=>{if(event.key==='Enter'){event.preventDefault();const text=query.value.trim();if(text)choose(text);}});
 use.addEventListener('click',()=>choose(query.value.trim()));
 modal.addEventListener('shown.bs.modal',()=>query.focus());modal.addEventListener('hidden.bs.modal',()=>opener?.focus());
})();