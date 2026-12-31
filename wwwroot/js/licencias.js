(() => {
 'use strict';
 const tipo=document.querySelector('[data-licencia-tipo]');
 if(tipo){
  const cupos=document.querySelector('[name=Cupos]'),vence=document.querySelector('[name=Vence]');
  const ajustar=()=>{vence.required=tipo.selectedOptions[0].dataset.tipo==='Suscripcion';cupos.min=tipo.selectedOptions[0].dataset.tipo==='Libre'?'0':'1';};
  tipo.addEventListener('change',ajustar);ajustar();
 }
 const form=document.querySelector('[data-licencia-asignar]');if(!form)return;
 const casillas=[...form.querySelectorAll('[name=equipos]')],cuenta=form.querySelector('[data-licencia-cuenta]'),boton=form.querySelector('button.btn-primary');
 const libres=form.dataset.libres===''||form.dataset.libres===undefined?Infinity:Number(form.dataset.libres);
 const contar=()=>{
  const n=casillas.filter(c=>c.checked).length;boton.disabled=n===0||n>libres;
  cuenta.textContent=n>libres?'Marcaste '+n+' equipos y solo quedan '+libres+' cupos.':n===0?'Marca los equipos que usan esta licencia.':n+(n===1?' equipo marcado.':' equipos marcados.');
 };
 form.addEventListener('change',contar);contar();
})();
