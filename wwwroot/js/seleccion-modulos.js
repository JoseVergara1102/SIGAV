(() => {
 'use strict';
 const element=document.getElementById('seleccionModuloModal');if(!element)return;
 const focus=()=>element.querySelector('[data-module-card]')?.focus();
 if(window.bootstrap?.Modal){element.addEventListener('shown.bs.modal',focus,{once:true});bootstrap.Modal.getOrCreateInstance(element,{backdrop:'static',keyboard:false}).show();}
 else focus();
})();
