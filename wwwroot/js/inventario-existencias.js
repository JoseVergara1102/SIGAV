(() => {
 'use strict';
 function initialize() {
  // Un corte anterior a «Movimientos desde» reinicia el rango en el primer día de su mes.
  document.querySelectorAll('.iv-stock-filters:not([data-range-ready])').forEach(form => {
   form.dataset.rangeReady='true';
   const desde=form.elements.desde,corte=form.elements.corte;if(!desde||!corte)return;
   corte.addEventListener('change',()=>{if(corte.value&&desde.value>corte.value)desde.value=corte.value.slice(0,8)+'01';});
  });
  document.querySelectorAll('[data-stock-filters]:not([data-stock-ready])').forEach(form => {
   form.dataset.stockReady='true';
   const bodega=form.querySelector('[data-stock-bodega]'),ubicacion=form.querySelector('[data-stock-ubicacion]');
   const opciones=[...ubicacion.options].map(o=>o.cloneNode(true));
   function filtrar() {
    const anterior=ubicacion.value;
    ubicacion.replaceChildren(...opciones.filter(o=>!o.value||!bodega.value||o.dataset.bodega===bodega.value).map(o=>o.cloneNode(true)));
    ubicacion.value=[...ubicacion.options].some(o=>o.value===anterior)?anterior:'';
    if(ubicacion.value!==anterior)ubicacion.dispatchEvent(new Event('change',{bubbles:true}));
   }
   bodega.addEventListener('change',filtrar);filtrar();
  });
 }
 initialize();document.addEventListener('sigav:content-updated',initialize);
})();
