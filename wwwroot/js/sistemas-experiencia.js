(()=>{
 'use strict';
 if(!document.querySelector('.af-workspace-nav'))return;
 const main=document.getElementById('mainContent');if(!main)return;
 // Reunir grupos consecutivos de acciones sin mover formularios fuera de su contexto.
 for(const group of Array.from(main.children).filter(el=>el.matches('div.af-actions'))){
  let next=group.nextElementSibling;
  while(next?.matches('div.af-actions')){group.append(...Array.from(next.childNodes));next.remove();next=group.nextElementSibling;group.classList.add('af-unified-actions');}
 }
 const dossier=main.querySelector('.cmms-dossier-nav');
 if(dossier){
  const tabs=Array.from(dossier.querySelectorAll('a[href^="#"]')).map(link=>({link,panel:document.getElementById(link.hash.slice(1))})).filter(x=>x.panel);
  if(tabs.length>1){
   dossier.classList.add('af-dossier-tabs');dossier.setAttribute('role','tablist');
   tabs.forEach(({link,panel},i)=>{link.id='af-dossier-tab-'+i;link.setAttribute('role','tab');link.setAttribute('aria-controls',panel.id);panel.setAttribute('role','tabpanel');panel.setAttribute('aria-labelledby',link.id);panel.tabIndex=0;panel.classList.add('af-dossier-panel');});
   function activate(index,focus=false){tabs.forEach(({link,panel},i)=>{panel.hidden=i!==index;link.setAttribute('aria-selected',String(i===index));link.tabIndex=i===index?0:-1;});if(focus)tabs[index].link.focus();}
   const fromHash=()=>{const i=tabs.findIndex(x=>x.link.hash===location.hash);if(i>=0)activate(i);};
   tabs.forEach(({link},i)=>{link.addEventListener('click',event=>{event.preventDefault();activate(i);history.replaceState(null,'',link.hash);});link.addEventListener('keydown',event=>{let next;if(event.key==='ArrowRight')next=(i+1)%tabs.length;if(event.key==='ArrowLeft')next=(i+tabs.length-1)%tabs.length;if(event.key==='Home')next=0;if(event.key==='End')next=tabs.length-1;if(next!==undefined){event.preventDefault();activate(next,true);history.replaceState(null,'',tabs[next].link.hash);}});});
   activate(0);fromHash();window.addEventListener('hashchange',fromHash);
  }
 }
 const reports=main.querySelector('[data-report-form]');
 if(reports){
  const select=reports.querySelector('[name=tipo]'),box=main.querySelector('[data-report-context]');
  const inventory=['ubicacionId','categoriaId','responsableId'];
  const configs={
   Inventario:['Inventario detallado','Incluye el detalle de los equipos consultados; puede contener bajas y desactivados según el inventario.',inventory],
   Cantidades:['Cantidades del inventario vigente','Equipos activos por categoría. Monitores, teclados y mouse asociados se muestran separados.',inventory],
   Ubicaciones:['Distribución por ubicación','Cantidad de equipos vigentes en su ubicación actual.',inventory],
   Responsables:['Distribución por responsable','Equipos vigentes asignados y registros sin responsable.',inventory],
   Antivirus:['Antivirus en computadores','Distingue instalado, no instalado y sin verificar en las categorías de cómputo.',inventory],
   Monitores:['Monitores asociados','Marca, modelo, serial y características del monitor externo documentado.',inventory],
   Garantias:['Garantías','Fecha de referencia y próximos 30 días; consulta las fechas registradas y valida la cobertura.',[...inventory,'corte']],
   Depreciacion:['Depreciación de referencia','Estimación con valores y fechas registrados. No genera asientos contables oficiales.',[...inventory,'corte']],
   Costos:['Costos documentados','Adquisición más mantenimiento finalizado hasta el corte. No representa TCO completo.',[...inventory,'corte']],
   Mantenimientos:['Intervenciones de mantenimiento','Órdenes por ubicación; categoría, custodio y fecha de referencia no filtran este informe.',['ubicacionId']],
   Incidencias:['Incidencias de equipos','Casos de soporte por ubicación.',['ubicacionId']],
   Licencias:['Software y licencias','Resumen de licencias e instalaciones registradas; no utiliza filtros de equipo.',[]],
   Bajas:['Solicitudes de baja','Solicitudes y decisiones de retiro por ubicación.',['ubicacionId']]
  };
  const update=()=>{const config=configs[select.value];if(!config)return;box.hidden=false;box.querySelector('[data-report-title]').textContent=config[0];box.querySelector('[data-report-description]').textContent=config[1];for(const group of reports.querySelectorAll('[data-report-filter]')){const enabled=config[2].includes(group.dataset.reportFilter);group.hidden=!enabled;for(const input of group.querySelectorAll('input,select,textarea,button'))input.disabled=!enabled;}};
  select.addEventListener('change',update);reports.addEventListener('reset',()=>setTimeout(update,0));update();
 }
 for(const form of main.querySelectorAll('form[method="post" i]')){
  const fields=Array.from(form.querySelectorAll('input:not([type=hidden]):not([type=submit]),select,textarea')).filter(x=>!x.disabled);
  if(fields.length<3)continue;
  const status=document.createElement('p');status.className='af-form-state';status.textContent='Los cambios se guardan al enviar el formulario.';status.setAttribute('role','status');form.append(status);
  let dirty=false;
  const changed=()=>{if(dirty)return;dirty=true;status.dataset.dirty='true';status.textContent='Cambios pendientes de guardar';};
  form.addEventListener('input',changed);form.addEventListener('change',changed);
  form.addEventListener('reset',()=>{dirty=false;delete status.dataset.dirty;status.textContent='Formulario restablecido.';});
  form.addEventListener('submit',event=>setTimeout(()=>{if(!event.defaultPrevented){status.textContent='Enviando información…';}},0));
 }
 if(location.pathname.toLowerCase().includes('/documentos')){
  for(const input of main.querySelectorAll('input[type=file]')){
   const preview=document.createElement('div');preview.className='af-file-preview';preview.hidden=true;const image=document.createElement('img'),description=document.createElement('span');image.alt='Vista previa del archivo seleccionado';preview.append(image,description);input.after(preview);let objectUrl;
   function reset(){if(objectUrl)URL.revokeObjectURL(objectUrl);objectUrl=undefined;image.removeAttribute('src');preview.hidden=true;input.setCustomValidity('');}
   input.addEventListener('change',()=>{reset();const file=input.files?.[0];if(!file)return;preview.hidden=false;if(file.size>10*1024*1024){input.setCustomValidity('El archivo supera el máximo de 10 MB.');description.textContent='Selecciona un archivo de hasta 10 MB.';image.hidden=true;input.reportValidity();return;}description.textContent=file.name+' · '+(file.size/1024).toLocaleString('es-CO',{maximumFractionDigits:1})+' KB · Pendiente de cargar';image.hidden=!['image/png','image/jpeg'].includes(file.type);if(!image.hidden){objectUrl=URL.createObjectURL(file);image.src=objectUrl;}});
   input.form?.addEventListener('reset',reset);window.addEventListener('pagehide',()=>{if(objectUrl)URL.revokeObjectURL(objectUrl);});
  }
 }
})();