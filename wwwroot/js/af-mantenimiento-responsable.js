(()=>{
 'use strict';const mode=document.getElementById('modalidad');if(!mode)return;
 function update(){for(const [selector,value]of [['[data-mantenimiento-interno]','Interno'],['[data-mantenimiento-cuenta]','Cuenta'],['[data-mantenimiento-libre]','Libre'],['[data-mantenimiento-externo]','Externo']]){const group=document.querySelector(selector),select=group?.querySelector('select,input');if(!select)continue;const active=mode.value===value;group.hidden=!active;select.disabled=!active;select.required=active;}}
 mode.addEventListener('change',update);mode.form?.addEventListener('reset',()=>setTimeout(update,0));update();
})();