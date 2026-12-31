(() => {
 'use strict';
 if(window.__sigavContabilidad)return;window.__sigavContabilidad=true;
 const $=(s,r=document)=>r.querySelector(s),$$=(s,r=document)=>[...r.querySelectorAll(s)];
 const fmt=new Intl.NumberFormat('es-CO',{minimumFractionDigits:2,maximumFractionDigits:2}),n=v=>Number(v)||0,cent=v=>Math.round(n(v)*100);
 const el=(tag,attrs={},...kids)=>{const e=document.createElement(tag);for(const [k,v] of Object.entries(attrs))if(k==='text')e.textContent=v;else if(v!==null&&v!==undefined&&v!==false)e.setAttribute(k,v===true?'':v);e.append(...kids);return e;};
 // Acepta 1.234,56 · 1,234.56 · 1234.56 · (1234)
 function numero(t){t=String(t||'').replace(/[$\s\u00a0]/g,'');if(!t)return '';const neg=/^\(.*\)$/.test(t)||t.startsWith('-');t=t.replace(/[()\-]/g,'');const c=t.lastIndexOf(','),p=t.lastIndexOf('.');if(c>=0&&p>=0)t=c>p?t.replace(/\./g,'').replace(',','.'):t.replace(/,/g,'');else if(c>=0)t=/^\d{1,3}(,\d{3})+$/.test(t)?t.replace(/,/g,''):t.replace(',','.');else if(/^\d{1,3}(\.\d{3})+$/.test(t))t=t.replace(/\./g,'');return /^\d+(\.\d+)?$/.test(t)?(neg?'-':'')+t:null;}
 function fecha(t){t=String(t||'').trim();let m=t.match(/^(\d{4})[-/](\d{1,2})[-/](\d{1,2})/);if(m)return `${m[1]}-${m[2].padStart(2,'0')}-${m[3].padStart(2,'0')}`;m=t.match(/^(\d{1,2})[-/](\d{1,2})[-/](\d{4})/);return m?`${m[3]}-${m[2].padStart(2,'0')}-${m[1].padStart(2,'0')}`:t?null:'';}

 // Buscador de cuentas, terceros y auxiliares.
 const estados=new WeakMap();
 async function buscar(input){
  const box=input.closest('.cn-buscar'),list=$('.cn-sugerencias',box),prev=estados.get(input);prev?.abort?.abort();const st={abort:new AbortController()};estados.set(input,st);
  list.hidden=false;list.replaceChildren(el('p',{text:'Buscando…'}));
  try{const u=new URL($('[data-cn-buscar-url]').dataset.cnBuscarUrl,location.href);u.search=new URLSearchParams({clase:input.dataset.cnBuscar,q:input.value.trim(),tipo:input.dataset.tipo||'',todas:input.hasAttribute('data-todas')});const r=await fetch(u,{signal:st.abort.signal,cache:'no-store'});if(!r.ok)throw Error();const data=await r.json();if(estados.get(input)!==st)return;
   list.replaceChildren(...(data.length?data.map(x=>{const b=el('button',{type:'button',text:x.Nombre},el('small',{text:x.Codigo}));b.addEventListener('click',()=>elegir(input,x));return b;}):[el('p',{text:'Sin coincidencias.'})]));
  }catch(e){if(e.name!=='AbortError'&&estados.get(input)===st)list.replaceChildren(el('p',{text:'No fue posible buscar. Intenta de nuevo.'}));}
 }
 function elegir(input,x){const box=input.closest('.cn-buscar'),id=$('[data-cn-id]',box);input.value=x.Codigo+' · '+x.Nombre;input.setCustomValidity('');id.value=x.Id;$('.cn-sugerencias',box).hidden=true;box.dispatchEvent(new CustomEvent('cn:elegido',{bubbles:true,detail:x}));input.focus();}
 const campo=(clase,nombre,id,texto,etq,extra={})=>{const i=el('input',{type:'search',class:'form-control',autocomplete:'off',placeholder:etq+'…','aria-label':etq,'data-cn-buscar':clase,...extra});i.value=texto||'';const h=el('input',{type:'hidden','data-cn-id':true,'data-k':nombre});h.value=id||'';return el('div',{class:'cn-buscar'},h,i,el('div',{class:'iv-suggestions cn-sugerencias',hidden:true}));};
 const dato=(nombre,valor,etq,tipo='text',extra={})=>{const i=el('input',{type:tipo,class:'form-control','data-k':nombre,'aria-label':etq,placeholder:etq,...(tipo==='number'?{step:'any'}:{}),...extra});i.value=valor??'';return i;};
 const rotulado=(etq,nodo)=>el('label',{class:'cn-rot'},el('span',{text:etq}),nodo);
 const lista=(nombre,valor,etq,plantilla)=>{const s=el('select',{class:'form-select','data-k':nombre,'aria-label':etq});s.append(plantilla.content.cloneNode(true));if(s.options[0]&&!s.options[0].textContent)s.options[0].textContent=etq;s.value=valor||'';return s;};
 const leer=f=>Object.fromEntries($$('[data-k]',f).map(i=>[i.dataset.k,i.value]));

 // Comprobante
 function linea(x={}){
  const form=$('[data-cn-comprobante]');const medio=el('select',{class:'form-select','data-k':'MedioPago','aria-label':'Medio de pago'},...['','Transferencia','Consignacion','Efectivo','Cheque','Tarjeta','Otro'].map(v=>el('option',{value:v,text:v==='Consignacion'?'Consignación':v||'Medio de pago'})));medio.value=x.MedioPago||'';
  const mas=el('details',{class:'cn-mas'},el('summary',{text:'Documento, base, pago y auxiliar'}),el('div',{class:'cn-mas-grid'},rotulado('Documento',dato('DocRef',x.DocRef,'Documento','text',{maxlength:50})),rotulado('Fecha documento',dato('FechaRef',x.FechaRef,'Fecha del documento','date')),rotulado('Vence',dato('Vence',x.Vence,'Vencimiento','date')),rotulado('Base',dato('Base',x.Base,'Base','number')),rotulado('Tasa %',dato('Tasa',x.Tasa,'Tasa','number')),rotulado('Medio de pago',medio),rotulado('Referencia de pago',dato('RefPago',x.RefPago,'Referencia de pago','text',{maxlength:60})),el('div',{},el('span',{class:'cn-rot-t',text:'Auxiliar'}),campo('auxiliar','AuxiliarId',x.AuxiliarId,x.AuxiliarTexto,'Auxiliar'))));
  mas.open=!!(x.DocRef||x.Base||x.MedioPago||x.AuxiliarId);const quitar=el('button',{type:'button',class:'btn btn-sm btn-outline-danger','data-cn-quitar':true,'aria-label':'Quitar línea',text:'×'});
  const f=el('div',{class:'cn-fila'},el('span',{class:'cn-orden'}),campo('cuenta','CuentaId',x.CuentaId,x.CuentaTexto,'Cuenta',{required:true}),campo('tercero','TerceroId',x.TerceroId,x.TerceroTexto,'Tercero'),lista('CentroId',x.CentroId,'Centro',$('[data-cn-centros]',form)),dato('Detalle',x.Detalle,'Descripción','text',{maxlength:300}),dato('Debito',n(x.Debito)?x.Debito:'','Débito','number',{min:0,class:'form-control cn-num'}),dato('Credito',n(x.Credito)?x.Credito:'','Crédito','number',{min:0,class:'form-control cn-num'}),quitar,mas);
  for(const k of ['Cuenta','Tercero','Centro'])if(x[k])f.dataset[k.toLowerCase()]=x[k];
  return f;
 }
 function totales(){const form=$('[data-cn-comprobante]');if(!form)return;let d=0,c=0;$$('.cn-fila',form).forEach((f,i)=>{$('.cn-orden',f).textContent=i+1;d+=cent($('[data-k=Debito]',f).value);c+=cent($('[data-k=Credito]',f).value);});$('[data-cn-deb]').textContent=fmt.format(d/100);$('[data-cn-cre]').textContent=fmt.format(c/100);const x=$('[data-cn-dif]');x.textContent=fmt.format((d-c)/100);x.className=d===c?'iv-positive':'iv-negative';}
 function lineasJson(form){return JSON.stringify($$('.cn-fila',form).map(f=>{const o=leer(f);for(const k of ['Cuenta','Tercero','Centro'])if(!o[k+'Id']&&f.dataset[k.toLowerCase()])o[k]=f.dataset[k.toLowerCase()];o.CuentaTexto=$('[data-cn-buscar=cuenta]',f).value;o.TerceroTexto=$('[data-cn-buscar=tercero]',f).value;o.AuxiliarTexto=$('[data-cn-buscar=auxiliar]',f).value;return o;}).filter(o=>o.CuentaId||o.Cuenta||n(o.Debito)||n(o.Credito)));}
 function pegar(){
  const area=$('[data-cn-pegar]'),estado=$('[data-cn-pegar-estado]'),filas=[],errores=[];
  area.value.split(/\r?\n/).forEach((t,i)=>{if(!t.trim())return;const c=t.split('\t').map(v=>v.trim());if(i===0&&!/^\d+$/.test(c[0]))return;const d=numero(c[3]),h=numero(c[4]),b=numero(c[9]),s=numero(c[10]),fr=fecha(c[7]),ve=fecha(c[8]);if(!c[0]||[d,h,b,s,fr,ve].includes(null)){errores.push(i+1);return;}filas.push({Cuenta:c[0],CuentaTexto:c[0],Tercero:c[1],TerceroTexto:c[1],Centro:c[2],Debito:d,Credito:h,Detalle:c[5],DocRef:c[6],FechaRef:fr,Vence:ve,Base:b,Tasa:s});});
  if(errores.length){estado.textContent='Revisa las filas '+errores.slice(0,8).join(', ')+'. No se agregó ninguna.';return;}
  if(!filas.length){estado.textContent='No hay líneas para agregar.';return;}
  const cont=$('[data-cn-filas]');$$('.cn-fila',cont).forEach(f=>{const o=leer(f);if(!o.CuentaId&&!f.dataset.cuenta&&!n(o.Debito)&&!n(o.Credito))f.remove();});
  filas.forEach(x=>cont.append(linea(x)));area.value='';estado.textContent=filas.length+' línea(s) agregadas. Los códigos se validan al guardar.';totales();
 }

 // Tesorería
 async function abiertos(){
  const form=$('[data-cn-tesoreria]');if(!form)return;const turno=form._turno=(form._turno||0)+1;form._consulta?.abort();form._consulta=new AbortController();const cont=$('[data-cn-abiertos]',form),id=$('[name=TerceroId]',form).value;if(!id){cont.replaceChildren(el('p',{class:'iv-muted',text:'Selecciona el tercero.'}));neto();return;}
  const marcados=form._cruces||new Map(JSON.parse($('[name=Cruces]',form).value||'[]').map(x=>[x.CuentaId+'|'+x.DocRef,x]));form._cruces=marcados;cont.replaceChildren(el('p',{text:'Consultando documentos…'}));
  try{const u=new URL(form.dataset.url,location.href);u.search=new URLSearchParams({terceroId:id,clase:$('[name=Clase]',form).value,q:$('[data-cn-doc-filtro]',form).value.trim()});const r=await fetch(u,{cache:'no-store',signal:form._consulta.signal});if(!r.ok)throw Error();const data=await r.json();if(form._turno!==turno)return;
   if(!data.length){cont.replaceChildren(el('p',{class:'iv-muted',text:'No hay documentos con saldo. Puedes registrar un anticipo.'}));neto();return;}
   const body=el('tbody');for(const x of data){const k=x.CuentaId+'|'+x.DocRef,m=marcados.get(k),chk=el('input',{type:'checkbox','aria-label':'Incluir '+x.DocRef}),val=el('input',{type:'number',step:'0.01',min:'0.01',max:x.Saldo,class:'form-control form-control-sm cn-num','aria-label':'Valor para '+x.DocRef});chk.checked=!!m;val.value=m?m.Valor:'';val.disabled=!m;
    const sync=()=>{val.disabled=!chk.checked;if(chk.checked){if(!val.value)val.value=x.Saldo;marcados.set(k,{CuentaId:x.CuentaId,DocRef:x.DocRef,Valor:n(val.value)});}else{val.value='';marcados.delete(k);}neto();};chk.addEventListener('change',sync);val.addEventListener('input',sync);
    body.append(el('tr',{},el('td',{},chk),el('td',{text:x.DocRef}),el('td',{text:x.Cuenta}),el('td',{text:x.Fecha}),el('td',{text:x.Vence}),el('td',{class:'cn-num',text:fmt.format(x.Saldo)}),el('td',{},val)));}
   cont.replaceChildren(el('div',{class:'table-responsive cn-alto'},el('table',{class:'table table-sm align-middle'},el('thead',{},el('tr',{},...['','Documento','Cuenta','Fecha','Vence','Saldo','Valor'].map(t=>el('th',{text:t})))),body)));neto();
  }catch(e){if(e.name!=='AbortError'&&form._turno===turno)cont.replaceChildren(el('p',{class:'iv-negative',text:'No fue posible consultar los documentos.'}));}
 }
 function otro(x={}){return el('div',{class:'cn-fila cn-fila-otro'},campo('cuenta','CuentaId',x.CuentaId,x.CuentaTexto,'Cuenta',{required:true}),lista('CentroId',x.CentroId,'Centro de costo',document.querySelector('[data-cn-centros]')),dato('Detalle',x.Detalle,'Descripción','text',{maxlength:300}),dato('Valor',x.Valor,'Valor (+ débito, − crédito)','number'),dato('Base',x.Base,'Base','number',{min:0}),dato('Tasa',x.Tasa,'Tasa %','number',{min:0}),el('button',{type:'button',class:'btn btn-sm btn-outline-danger','data-cn-quitar':true,'aria-label':'Quitar',text:'×'}));}
 function neto(){const form=$('[data-cn-tesoreria]');if(!form)return;const docs=[...(form._cruces||new Map()).values()].reduce((a,x)=>a+cent(x.Valor),0),ant=cent($('[name=Anticipo]',form).value),otros=$$('[data-k=Valor]',form).reduce((a,i)=>a+cent(i.value),0),pago=$('[name=Clase]',form).value==='Pago';$('[data-cn-t-docs]').textContent=fmt.format(docs/100);const t=docs+ant+(pago?otros:-otros),e=$('[data-cn-t-neto]');e.textContent=fmt.format(t/100);e.className=t>0?'iv-positive':'iv-negative';}

 // Programación de pagos: la selección se conserva al cambiar los filtros.
 const clave=x=>x.TerceroId+'|'+x.CuentaId+'|'+x.DocRef;
 async function disponibles(){
  const form=$('[data-cn-programacion]');if(!form)return;const turno=form._turno=(form._turno||0)+1;form._consulta?.abort();form._consulta=new AbortController();const cont=$('[data-cn-p-docs]',form),sel=form._sel;cont.replaceChildren(el('p',{text:'Consultando documentos…'}));
  try{const u=new URL(form.dataset.url,location.href);u.search=new URLSearchParams({id:$('[name=Id]',form).value,...Object.fromEntries($$('[data-cn-p-filtro]',form).map(i=>[i.dataset.cnPFiltro,i.value.trim()]))});const r=await fetch(u,{cache:'no-store',signal:form._consulta.signal});if(!r.ok)throw Error();const data=await r.json();if(form._turno!==turno)return;
   if(!data.Filas.length){cont.replaceChildren(el('p',{class:'iv-muted',text:'No hay documentos con saldo disponible para estos filtros. Las facturas aparecen aquí cuando están contabilizadas.'}));return;}
   const todos=el('input',{type:'checkbox','aria-label':'Seleccionar todos los que se muestran'}),marcas=[];const body=el('tbody');
   for(const x of data.Filas){const k=clave(x),m=sel.get(k),chk=el('input',{type:'checkbox','aria-label':'Incluir '+x.DocRef+' de '+x.Tercero}),val=el('input',{type:'number',step:'0.01',min:'0.01',max:x.Disponible,class:'form-control form-control-sm cn-num','aria-label':'Valor para '+x.DocRef});chk.checked=!!m;val.value=m?m.Valor:'';val.disabled=!m;
    const sync=()=>{val.disabled=!chk.checked;if(chk.checked){if(!val.value)val.value=x.Disponible;sel.set(k,{TerceroId:x.TerceroId,CuentaId:x.CuentaId,DocRef:x.DocRef,Valor:n(val.value),Tercero:x.Tercero});}else{val.value='';sel.delete(k);}seleccion();};
    chk.addEventListener('change',()=>{sync();todos.checked=marcas.every(c=>c.chk.checked);});val.addEventListener('input',sync);marcas.push({chk,sync});
    body.append(el('tr',{},el('td',{},chk),el('td',{},x.Tercero,el('br'),el('small',{class:'iv-muted',text:x.Identificacion})),el('td',{text:x.DocRef}),el('td',{text:x.Vence}),el('td',{class:x.Vencido>0?'iv-negative':'',text:x.Vencido>0?x.Vencido+' días':'Al día'}),el('td',{class:'cn-num',text:fmt.format(x.Disponible)}),el('td',{},val)));}
   todos.checked=marcas.every(c=>c.chk.checked);todos.addEventListener('change',()=>marcas.forEach(c=>{if(c.chk.checked!==todos.checked){c.chk.checked=todos.checked;c.sync();}}));
   cont.replaceChildren(el('div',{class:'table-responsive cn-alto'},el('table',{class:'table table-sm align-middle'},el('thead',{},el('tr',{},el('th',{},todos),...['Proveedor','Documento','Vence','Vencido','Disponible','Valor a pagar'].map(t=>el('th',{text:t})))),body)));
   if(data.Total>data.Filas.length)cont.append(el('p',{class:'iv-muted',text:`Se muestran ${data.Filas.length} de ${data.Total}. Usa los filtros para ver los demás.`}));
  }catch(e){if(e.name!=='AbortError'&&form._turno===turno)cont.replaceChildren(el('p',{class:'iv-negative',text:'No fue posible consultar los documentos.'}));}
 }
 function seleccion(){
  const form=$('[data-cn-programacion]');if(!form)return;const g=new Map();let total=0;for(const x of form._sel.values()){const y=g.get(x.TerceroId)||{Tercero:x.Tercero,N:0,V:0};y.N++;y.V+=cent(x.Valor);total+=cent(x.Valor);g.set(x.TerceroId,y);}
  const cont=$('[data-cn-p-sel]',form);cont.replaceChildren(...(g.size?[...g].sort((a,b)=>a[1].Tercero.localeCompare(b[1].Tercero,'es')).map(([id,y])=>{const b=el('button',{type:'button',class:'btn btn-sm btn-outline-danger','aria-label':'Quitar '+y.Tercero,text:'×'});b.addEventListener('click',()=>{for(const [k,x] of [...form._sel])if(x.TerceroId===id)form._sel.delete(k);seleccion();disponibles();});return el('div',{class:'cn-p-fila'},el('span',{text:y.Tercero}),el('small',{class:'iv-muted',text:y.N+(y.N===1?' documento':' documentos')}),el('strong',{class:'cn-num',text:fmt.format(y.V/100)}),b);}):[el('p',{class:'iv-muted',text:'Marca los documentos que vas a pagar.'})]));
  $('[data-cn-p-cuenta]',form).textContent=g.size?`${g.size} proveedor(es) · ${form._sel.size} documento(s)`:'';$('[data-cn-p-total]',form).textContent=fmt.format(total/100);const tope=cent($('[name=Tope]',form).value),r=$('[data-cn-p-resta]',form);r.textContent=tope?(total>tope?'Supera el tope por ':'Disponible del tope ')+fmt.format(Math.abs(tope-total)/100):'';r.className=total>tope?'iv-negative':'iv-positive';
 }
 function pagar(){const form=$('[data-cn-pagar]');if(!form)return;let t=0;const f=$$('[data-cn-pagar-ter]',form);for(const c of f){const r=c.closest('tr'),i=$('[data-cn-pagar-ref]',r);i.disabled=!c.checked;i.required=c.checked&&!!i.dataset.exige;if(c.checked)t+=cent($('[data-valor]',r).dataset.valor);}$('[data-cn-pagar-total]',form).textContent=fmt.format(t/100);$('[data-cn-pagar-todos]',form).checked=f.every(c=>c.checked);$('button.btn-primary',form).disabled=!t;}

 // Causación
 function item(x={}){const form=$('[data-cn-causacion]');return el('div',{class:'cn-fila cn-fila-item'},rotulado('Concepto',lista('ConceptoId',x.ConceptoId,'Seleccionar…',$('[data-cn-conceptos]',form))),rotulado('Centro de costo',lista('CentroId',x.CentroId,'Sin centro',$('[data-cn-centros]',form))),rotulado('Descripción',dato('Detalle',x.Detalle,'Descripción','text',{maxlength:300})),rotulado('Base',dato('Base',x.Base,'Base','number',{min:0.01,required:true})),rotulado('IVA %',dato('IvaTasa',x.IvaTasa??0,'IVA %','number',{min:0,max:100})),el('button',{type:'button',class:'btn btn-sm btn-outline-danger','data-cn-quitar':true,'aria-label':'Quitar concepto',text:'×'}));}
 function factura(){const form=$('[data-cn-causacion]');if(!form)return;let b=0,i=0;$$('.cn-fila',form).forEach(f=>{const o=leer(f);b+=cent(o.Base);i+=Math.round(cent(o.Base)*n(o.IvaTasa)/100);});$('[data-cn-t-base]').textContent=fmt.format(b/100);$('[data-cn-t-iva]').textContent=fmt.format(i/100);$('[data-cn-t-total]').textContent=fmt.format((b+i)/100);}

 function cruce(){const form=$('[data-cn-cruzar]');if(!form)return;const s={L:0,E:0},c=$$('[data-cn-partida]:checked');c.forEach(i=>s[i.dataset.cnPartida]+=cent(i.dataset.valor));$('[data-cn-cruce-estado]').textContent=`Libros ${fmt.format(s.L/100)} · Extracto ${fmt.format(s.E/100)}`;$('button',form).disabled=!c.length||s.L!==s.E;}

 function iniciar(){
  const comp=$('[data-cn-comprobante]');if(comp&&!comp.dataset.listo){comp.dataset.listo='1';const cont=$('[data-cn-filas]',comp);let v=[];try{v=JSON.parse($('[data-cn-lineas]',comp).value||'[]');}catch{}while(v.length<2)v.push({});v.forEach(x=>cont.append(linea(x)));totales();}
  const tes=$('[data-cn-tesoreria]');if(tes&&!tes.dataset.listo){tes.dataset.listo='1';let v=[];try{v=JSON.parse($('[name=Otros]',tes).value||'[]');}catch{}v.forEach(x=>$('[data-cn-otros]',tes).append(otro(x)));abiertos();}
  const cau=$('[data-cn-causacion]');if(cau&&!cau.dataset.listo){cau.dataset.listo='1';let v=[];try{v=JSON.parse($('[name=Items]',cau).value||'[]');}catch{}if(!v.length)v.push({});v.forEach(x=>$('[data-cn-items]',cau).append(item(x)));factura();}
  const pro=$('[data-cn-programacion]');if(pro&&!pro.dataset.listo){pro.dataset.listo='1';let v=[];try{v=JSON.parse($('[name=Items]',pro).value||'[]');}catch{}pro._sel=new Map(v.map(x=>[clave(x),x]));seleccion();disponibles();}
  cruce();pagar();
 }
 document.addEventListener('input',e=>{const t=e.target;
  if(t.matches('[data-cn-buscar]')){const box=t.closest('.cn-buscar');$('[data-cn-id]',box).value='';t.setCustomValidity('');const f=t.closest('.cn-fila');if(f)delete f.dataset[t.dataset.cnBuscar];const previo=estados.get(t);clearTimeout(previo?.timer);previo?.abort?.abort();const st={};estados.set(t,st);const resultados=$('.cn-sugerencias',box);resultados.replaceChildren();resultados.hidden=true;
   const tes=t.closest('[data-cn-tesoreria]');if(tes&&$('[name=TerceroId]',box)){tes._cruces=new Map();$('[name=Cruces]',tes).value='[]';tes._turno=(tes._turno||0)+1;tes._consulta?.abort();$('[data-cn-abiertos]',tes).replaceChildren(el('p',{class:'iv-muted',text:'Selecciona el tercero.'}));neto();}
   if(!t.value.trim())return;st.timer=setTimeout(()=>buscar(t),220);return;}
  if(t.matches('[data-cn-p-filtro]')){clearTimeout(t._t);t._t=setTimeout(disponibles,300);}if(t.matches('[data-cn-programacion] [name=Tope]'))seleccion();
  if(t.matches('[data-cn-ref-comun]'))$$('[data-cn-pagar-ref]:not(:disabled)',t.form).forEach(i=>i.value=t.value);
  if(t.closest('[data-cn-comprobante]'))totales();if(t.closest('[data-cn-tesoreria]')){if(t.matches('[data-cn-doc-filtro]')){clearTimeout(t._t);t._t=setTimeout(abiertos,300);}else neto();}if(t.closest('[data-cn-causacion]'))factura();});
 document.addEventListener('change',e=>{const t=e.target;if(t.matches('[data-k=ConceptoId]')){const o=t.selectedOptions[0];$('[data-k=IvaTasa]',t.closest('.cn-fila')).value=o?.dataset.iva||0;factura();}if(t.matches('[data-cn-partida]'))cruce();if(t.matches('[data-cn-pagar-todos]'))$$('[data-cn-pagar-ter]',t.form).forEach(c=>c.checked=t.checked);if(t.matches('[data-cn-pagar-todos],[data-cn-pagar-ter]')){pagar();const c=$('[data-cn-ref-comun]',t.form).value;if(c)$$('[data-cn-pagar-ref]:not(:disabled)',t.form).forEach(i=>i.value||=c);}});
 document.addEventListener('cn:elegido',e=>{if(e.target.closest('[data-cn-tesoreria]')&&$('[name=TerceroId]',e.target)){const f=$('[data-cn-tesoreria]');f._cruces=new Map();abiertos();}
  const fila=e.target.closest('.cn-fila');if(fila&&e.detail.ExigeDocumento!==undefined&&$('.cn-mas',fila)){const x=e.detail;if(x.ExigeDocumento||x.ExigeBase||x.ExigeAuxiliar||x.Tipo==='Caja'||x.Tipo==='Banco')$('.cn-mas',fila).open=true;if(x.ExigeBase&&x.Tasa)$('[data-k=Tasa]',fila).value=x.Tasa;}});
 document.addEventListener('click',e=>{const t=e.target;if(!t.closest('.cn-buscar'))$$('.cn-sugerencias').forEach(l=>l.hidden=true);
  if(t.closest('[data-cn-imprimir]'))print();if(t.closest('[data-cn-agregar]')){const f=linea();$('[data-cn-filas]').append(f);totales();$('[data-cn-buscar]',f).focus();}if(t.closest('[data-cn-otro]'))$('[data-cn-otros]').append(otro());if(t.closest('[data-cn-item]'))$('[data-cn-items]').append(item());if(t.closest('[data-cn-pegar-cargar]'))pegar();
  const q=t.closest('[data-cn-quitar]');if(q){q.closest('.cn-fila').remove();totales();neto();factura();}});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&e.target.matches?.('[data-cn-buscar]'))$('.cn-sugerencias',e.target.closest('.cn-buscar')).hidden=true;if(e.key==='ArrowDown'){const b=e.target.closest?.('.cn-buscar');const bs=b&&!$('.cn-sugerencias',b).hidden?$('.cn-sugerencias button',b):[];if(bs.length){e.preventDefault();(bs[bs.indexOf(e.target)+1]||bs[0]).focus();}}});
 // Se ejecuta antes que la navegación general para enviar los datos completos.
 document.addEventListener('submit',e=>{const form=e.target;
  if(form.matches('[data-cn-form]'))for(const i of $$('[data-cn-buscar]',form)){const f=i.closest('.cn-fila');if(i.value.trim()&&!$('[data-cn-id]',i.closest('.cn-buscar')).value&&!(f&&f.dataset[i.dataset.cnBuscar])){e.preventDefault();e.stopImmediatePropagation();const d=i.closest('details');if(d)d.open=true;i.setCustomValidity('Selecciona un resultado de la lista.');i.reportValidity();return;}}
  if(form.matches('[data-cn-comprobante]'))$('[name=Lineas]',form).value=lineasJson(form);
  if(form.matches('[data-cn-tesoreria]')){$('[name=Cruces]',form).value=JSON.stringify([...(form._cruces||new Map()).values()]);$('[name=Otros]',form).value=JSON.stringify($$('.cn-fila',form).map(f=>{const o=leer(f);return{CuentaId:n(o.CuentaId),CentroId:n(o.CentroId)||null,CuentaTexto:$('[data-cn-buscar]',f).value,Detalle:o.Detalle,Valor:n(o.Valor),Base:n(o.Base),Tasa:n(o.Tasa)};}));}
  if(form.matches('[data-cn-programacion]')){$('[name=Items]',form).value=JSON.stringify([...form._sel.values()]);if(!form._sel.size){e.preventDefault();e.stopImmediatePropagation();const p=$('[data-cn-p-sel]',form);p.replaceChildren(el('p',{class:'iv-negative',role:'alert',text:'Marca al menos un documento para guardar.'}));p.scrollIntoView({block:'center'});return;}}
  if(form.matches('[data-cn-pagar]'))$('[name=pagos]',form).value=JSON.stringify($$('[data-cn-pagar-ter]:checked',form).map(c=>({TerceroId:n(c.value),RefPago:$('[data-cn-pagar-ref]',c.closest('tr')).value.trim()})));
  if(form.matches('[data-cn-causacion]'))$('[name=Items]',form).value=JSON.stringify($$('.cn-fila',form).map(f=>{const o=leer(f);return{ConceptoId:n(o.ConceptoId),CentroId:n(o.CentroId),Detalle:o.Detalle,Base:n(o.Base),IvaTasa:n(o.IvaTasa)};}));
  if(form.matches('[data-cn-cruzar]'))$('[name=datos]',form).value=JSON.stringify({Libros:$$('[data-cn-partida=L]:checked').map(i=>i.value),Extracto:$$('[data-cn-partida=E]:checked').map(i=>i.value)});
  if(form.matches('[data-cn-extracto]')){const items=[],mal=[];$('textarea',form).value.split(/\r?\n/).forEach((t,i)=>{if(!t.trim())return;const c=t.split('\t').map(v=>v.trim()),f=fecha(c[0]),v=numero(c[3]);if(!f||!v){if(i>0||f)mal.push(i+1);return;}items.push({Fecha:f,Descripcion:c[1]||'Movimiento',Referencia:c[2]||'',Valor:v});});if(mal.length||!items.length){e.preventDefault();e.stopImmediatePropagation();$('[data-error]',form).textContent=mal.length?'Revisa las filas '+mal.slice(0,8).join(', ')+'.':'No hay movimientos.';return;}$('[name=datos]',form).value=JSON.stringify({SaldoExtracto:$('[data-saldo]',form).value,Items:items});}
 },true);
 document.addEventListener('sigav:content-updated',iniciar);iniciar();
})();
