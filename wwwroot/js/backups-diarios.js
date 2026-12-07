(() => {
 'use strict';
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
    input.disabled=!toggle.checked;input.required=toggle.checked;
    if(toggle.checked&&input.type==='date'&&!input.value)input.value=form.dataset.hoy;
   }
  };toggle.addEventListener('change',update);update();
 }
 const reason=form.elements.Observaciones;
 const updateReason=()=>{reason.required=form.elements.Realizada.value==='false'||form.elements.ExisteCopia.value==='false';};
 form.elements.Realizada.addEventListener('change',updateReason);form.elements.ExisteCopia.addEventListener('change',updateReason);updateReason();
})();
