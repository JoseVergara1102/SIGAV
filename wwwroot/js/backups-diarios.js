(() => {
 'use strict';
 const dia=document.querySelector('[data-backup-dia]');
 if(dia){
  const filas=[...dia.querySelectorAll('.backup-fila')];
  const mostrar=fila=>{
   const valor=fila.querySelector('[data-backup-resultado]').value;
   for(const campo of fila.querySelectorAll('[data-para]'))campo.hidden=!campo.dataset.para.split(' ').includes(valor);
   const nota=fila.querySelector('[data-nota]');nota.textContent=valor==='fallida'?'¿Por qué no se generó? *':'Observación';
   nota.closest('[data-para]').querySelector('input').required=valor==='fallida';
  };
  for(const fila of filas){fila.querySelector('[data-backup-resultado]').addEventListener('change',()=>mostrar(fila));mostrar(fila);}
  const todas=dia.querySelector('[data-backup-todas]');todas.hidden=filas.length<2;
  todas.addEventListener('click',()=>{for(const fila of filas){fila.querySelector('[data-backup-resultado]').value='nas';mostrar(fila);}});
 }
 const form=document.querySelector('[data-backup-control]');if(!form)return;
 const origin=form.querySelector('[data-backup-origen]');
 origin.addEventListener('change',()=>{
  const o=origin.selectedOptions[0];
  for(const [name,key] of [['Nas','nas'],['Ruta','rutanas'],['RutaNube','rutanube'],['RutaEquipo','rutaequipo'],['RutaServidorLocal','rutaservidor']])form.elements[name].value=o?.dataset[key]||'';
 });
 for(const toggle of form.querySelectorAll('[data-backup-toggle]')){
  const panel=form.querySelector(`[data-backup-panel="${toggle.dataset.backupToggle}"]`);
  const update=()=>{
   panel.hidden=!toggle.checked;
   for(const input of panel.querySelectorAll('input')){
    input.disabled=!toggle.checked;input.required=toggle.checked&&input.dataset.opcional!=='True';
    if(toggle.checked&&input.type==='date'&&!input.value&&input.dataset.opcional!=='True')input.value=form.dataset.hoy;
   }
  };toggle.addEventListener('change',update);update();
 }
 const reason=form.elements.Observaciones;
 const updateReason=()=>{reason.required=form.elements.Realizada.value==='false'||form.elements.ExisteCopia.value==='false';};
 form.elements.Realizada.addEventListener('change',updateReason);form.elements.ExisteCopia.addEventListener('change',updateReason);updateReason();
})();
