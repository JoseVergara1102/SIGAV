(() => {
 'use strict';
 const element=document.getElementById('seleccionModuloModal');if(!element)return;
 const cards=[...element.querySelectorAll('[data-module-card]')];
 // El último módulo usado recibe el foco: basta Enter para volver a él.
 const focus=()=>(element.querySelector('.es-ultimo')||cards[0])?.focus();
 if(window.bootstrap?.Modal){element.addEventListener('shown.bs.modal',focus,{once:true});bootstrap.Modal.getOrCreateInstance(element,{backdrop:'static',keyboard:false}).show();}
 else focus();
 element.addEventListener('keydown',event=>{
  if(event.ctrlKey||event.altKey||event.metaKey)return;
  if(/^[1-9]$/.test(event.key)){const card=cards[event.key-1];if(card){event.preventDefault();card.click();}return;}
  const index=cards.indexOf(document.activeElement);if(index<0)return;
  const columns=getComputedStyle(cards[0].parentElement).gridTemplateColumns.split(' ').length;
  const step={ArrowRight:1,ArrowLeft:-1,ArrowDown:columns,ArrowUp:-columns}[event.key];if(!step)return;
  event.preventDefault();cards[index+step]?.focus();
 });
})();
