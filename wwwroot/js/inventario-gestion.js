(() => {
 'use strict';
 if(window.__sigavInventarioGestion)return;window.__sigavInventarioGestion=true;
 function evaluacion(){
  const form=document.querySelector('[data-iv-evaluacion]');if(!form)return;
  const proveedor=form.querySelector('[name=ProveedorId]').value,orden=form.querySelector('[name=OrdenId]');
  for(const option of orden.options){if(!option.value)continue;option.hidden=option.dataset.proveedor!==proveedor;option.disabled=option.hidden;}
  if(orden.selectedOptions[0]?.disabled)orden.value='';
  const criterios=[...form.querySelectorAll('[data-iv-criterio]')],listos=criterios.every(c=>c.value&&c.validity.valid);
  form.querySelector('[data-iv-puntaje]').textContent=listos?(criterios.reduce((s,c)=>s+Number(c.value),0)*4).toFixed(0)+' / 100':'Completa los cinco criterios';
 }
 function nota(){
  const form=document.querySelector('[data-iv-nota]');if(!form)return;let total=0,marcados=0;
  for(const casilla of form.querySelectorAll('[data-iv-nota-incluir]')){const fila=casilla.closest('tr'),cantidad=fila.querySelector('[data-iv-nota-cantidad]'),valor=fila.querySelector('[data-iv-nota-valor]');cantidad.readOnly=valor.readOnly=!casilla.checked;if(casilla.checked){marcados++;total+=Number(cantidad.value)*Number(valor.value);}}
  total+=Number(form.querySelector('[name=Impuestos]').value)||0;
  form.querySelector('[data-iv-nota-total]').textContent=marcados?marcados+' artículo(s) · '+total.toLocaleString('es-CO',{style:'currency',currency:'COP'}):'Marca los artículos';
 }
 async function cargarRemision(button){
  const form=button.closest('[data-iv-consignacion]'),text=form.querySelector('[data-iv-remision-pegar]'),status=form.querySelector('[data-iv-remision-estado]'),raw=text.value;
  button.disabled=true;status.textContent='Validando todos los códigos de la remisión…';
  try{
   const lineas=raw.replace(/\r/g,'').split('\n').filter(l=>l.trim()).map((l,i)=>{const c=l.split('\t');if(c.length<2||c.length>5)throw Error('Fila '+(i+1)+': usa entre dos y cinco columnas separadas por tabulaciones.');return {fila:i+1,codigo:c[0].trim(),cantidad:c[1].trim(),costo:(c[2]||'0').trim()||'0',lote:(c[3]||'').trim(),vence:(c[4]||'').trim()};});
   if(!lineas.length||lineas.length>1000)throw Error('Pega entre una y mil filas de productos.');
   for(const l of lineas){if(!l.codigo||l.codigo.length>80||!/^\d+(\.\d{1,4})?$/.test(l.cantidad)||Number(l.cantidad)<=0||Number(l.cantidad)>999999999||!/^\d+(\.\d{1,6})?$/.test(l.costo)||Number(l.costo)>999999999||l.lote.length>60)throw Error('Fila '+l.fila+': revisa código, cantidad, valor y lote. Usa punto decimal y no incluyas separadores de miles.');if(l.vence&&(!/^\d{4}-\d{2}-\d{2}$/.test(l.vence)||Number.isNaN(Date.parse(l.vence+'T00:00:00Z'))||new Date(l.vence+'T00:00:00Z').toISOString().slice(0,10)!==l.vence))throw Error('Fila '+l.fila+': el vencimiento debe ser una fecha válida AAAA-MM-DD.');}
   const response=await fetch(form.dataset.ivIdentificar,{method:'POST',credentials:'same-origin',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('[name=__RequestVerificationToken]').value},body:JSON.stringify([...new Set(lineas.map(l=>l.codigo))])});
   if(!response.ok)throw Error('No se pudo validar el catálogo. Recarga el formulario y vuelve a intentarlo.');
   const productos=await response.json(),key=c=>c.toLocaleUpperCase('es'),grupos=new Map();
   for(const p of productos){const k=key(p.Consulta);if(!grupos.has(k))grupos.set(k,[]);grupos.get(k).push(p);}
   for(const l of lineas){const opciones=grupos.get(key(l.codigo))||[];if(opciones.length!==1)throw Error('Fila '+l.fila+': '+(opciones.length?'el código identifica varias fichas; usa el código interno con fabricante y presentación.':'no se encontró un artículo activo para el código '+l.codigo+'.'));l.producto=opciones[0];if(l.producto.Lote&&!l.lote||!l.producto.Lote&&l.lote||l.producto.Vencimiento&&!l.vence||!l.producto.Vencimiento&&l.vence)throw Error('Fila '+l.fila+': lote o vencimiento no corresponden al manejo del artículo '+l.producto.Codigo+'.');}
   if(!form.isConnected||text.value!==raw)throw Error('El formulario o el texto cambió durante la validación. Vuelve a preparar los renglones.');
   const box=form.querySelector('[data-iv-lineas]'),contenedor=box.querySelector('.iv-lines'),existentes=[...contenedor.querySelectorAll('[data-iv-line]')],base=existentes[0];
   const seleccionados=existentes.filter(r=>r.querySelector('[data-iv-articulo]').value);
   if(seleccionados.length+lineas.length>1000)throw Error('El documento completo no puede superar mil renglones.');
   const nuevos=lineas.map(l=>{const row=base.cloneNode(true),p=l.producto;const set=(selector,value)=>{const input=row.querySelector(selector);if(input){input.value=value;input.setCustomValidity('');}};set('[data-iv-articulo]',p.Id);set('[data-iv-producto]',p.Nombre);set('[data-iv-cantidad]',l.cantidad);set('[data-iv-costo]',l.costo);set('[data-iv-lote]',l.lote);set('[data-iv-vence]',l.vence);set('[name$=".OrdenDetalleId"]','');set('[name$=".ReferenciaDetalleId"]','');row.querySelector('[data-iv-lote]').required=p.Lote;row.querySelector('[data-iv-lote]').readOnly=!p.Lote;row.querySelector('[data-iv-vence]').required=p.Vencimiento;row.querySelector('[data-iv-vence]').readOnly=!p.Vencimiento;row.querySelector('[data-iv-unit]').textContent=[p.Codigo,p.Fabricante,p.Presentacion,p.Unidad].filter(Boolean).join(' · ');const resultados=row.querySelector('[data-iv-resultados]');resultados.replaceChildren();resultados.hidden=true;return row;});
   existentes.filter(r=>!seleccionados.includes(r)).forEach(r=>r.remove());contenedor.append(...nuevos);nuevos[0].querySelector('[data-iv-cantidad]').dispatchEvent(new Event('input',{bubbles:true}));
   text.value='';status.textContent=lineas.length+' renglones preparados. Revisa cantidades, lotes y valores antes de guardar.';
  }catch(error){status.textContent=error.message||'No se pudo preparar la remisión.';}finally{button.disabled=false;}
 }
 document.addEventListener('click',e=>{const button=e.target.closest('[data-iv-remision-cargar]');if(button)cargarRemision(button);});
 document.addEventListener('change',e=>{if(e.target.closest('[data-iv-evaluacion]'))evaluacion();if(e.target.closest('[data-iv-nota]'))nota();});
 document.addEventListener('input',e=>{if(e.target.closest('[data-iv-nota]'))nota();});
 document.addEventListener('sigav:content-updated',()=>{evaluacion();nota();});
 evaluacion();nota();
})();
