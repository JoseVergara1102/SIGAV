// Recorrido del Monitor RADIAN. Solo con el host en --copia --con-buzon (LocalDB y buzón simulado).
const fs=require('node:fs'),path=require('node:path');
const out=path.resolve('artifacts/contabilidad-interfaz'),session=JSON.parse(fs.readFileSync(path.join(out,'sesion.json'),'utf8')),base='http://127.0.0.1:5220',cdp='http://127.0.0.1:9240';
const sleep=ms=>new Promise(r=>setTimeout(r,ms));let ok=0,mal=0;const check=(c,t)=>{c?ok++:mal++;console.log((c?'OK: ':'FALLA: ')+t);};
(async()=>{
const pages=await(await fetch(cdp+'/json/list')).json(),socket=new WebSocket(pages.find(p=>p.type==='page').webSocketDebuggerUrl);await new Promise((r,j)=>{socket.onopen=r;socket.onerror=j;});let next=0;const pending=new Map(),errors=[];socket.onmessage=({data})=>{const m=JSON.parse(data);if(m.id){const p=pending.get(m.id);pending.delete(m.id);m.error?p.reject(Error(m.error.message)):p.resolve(m.result);}if(m.method==='Runtime.exceptionThrown')errors.push(m.params.exceptionDetails.exception?.description||m.params.exceptionDetails.text);};
const send=(method,params={})=>new Promise((resolve,reject)=>{const id=++next;pending.set(id,{resolve,reject});socket.send(JSON.stringify({id,method,params}));});
const ev=async code=>{const r=await send('Runtime.evaluate',{expression:'(async()=>{'+code+'})()',returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception?.description||r.exceptionDetails.text);return r.result.value;};
async function until(code,ms=25000){const s=Date.now();while(Date.now()-s<ms){try{if(await ev(code))return;}catch{}await sleep(100);}throw Error('No terminó: '+code.slice(0,110)+' · '+await ev("return (document.querySelector('.alert-danger')||document.querySelector('h1')||document.body).textContent.slice(0,400)+' @'+location.href;"));}
async function go(r){await send('Page.navigate',{url:'about:blank'});await send('Page.navigate',{url:base+r});await until(`return location.pathname===${JSON.stringify(r.split('?')[0])}&&document.readyState==='complete';`);}
async function foto(n){const {data}=await send('Page.captureScreenshot',{format:'png'});fs.writeFileSync(path.join(out,n+'.png'),Buffer.from(data,'base64'));}
async function buscar(sel,texto){await ev(`const i=document.querySelector(${JSON.stringify(sel)});i.focus();i.value=${JSON.stringify(texto)};i.dispatchEvent(new Event('input',{bubbles:true}));`);await until(`return document.querySelector(${JSON.stringify(sel)}).closest('.cn-buscar').querySelectorAll('.cn-sugerencias button').length>0;`);await ev(`document.querySelector(${JSON.stringify(sel)}).closest('.cn-buscar').querySelector('.cn-sugerencias button').click();`);}
await send('Page.enable');await send('Runtime.enable');await send('Network.enable');const sep=session.Cookie.indexOf('=');await send('Network.setCookie',{name:session.Cookie.slice(0,sep),value:session.Cookie.slice(sep+1),url:base,httpOnly:true});
const ancho=(w,h,m)=>send('Emulation.setDeviceMetricsOverride',{width:w,height:h,deviceScaleFactor:1,mobile:m});await ancho(1500,980,false);
const N='/Contabilidad/Radian';const texto=s=>ev("return document.querySelector("+JSON.stringify(s)+")?.textContent.replace(/\\s+/g,' ').trim()||'';");
const pon=(s,v)=>ev("const i=document.querySelector("+JSON.stringify(s)+");i.value="+JSON.stringify(v)+";i.dispatchEvent(new Event('input',{bubbles:true}));i.dispatchEvent(new Event('change',{bubbles:true}));");
const clic=s=>ev("document.querySelector("+JSON.stringify(s)+").click();");const ancha=()=>ev("return document.documentElement.scrollWidth>innerWidth+1;");
// Requiere las facturas ficticias cargadas en la copia.
const abrir=async n=>{await go(N+'?q='+n);const h=await ev("return document.querySelector('tbody .cn-link').getAttribute('href');");await go(h);};
const simular=async(sel,evento)=>{await clic(sel);await until("return /"+evento+"/.test([...document.querySelectorAll('.cn-simulacion .iv-timeline')].at(-1)?.textContent||'')&&document.readyState==='complete';");};
const F=a=>'form:has(input[value='+a+']) button',hay=a=>ev("return !!document.querySelector('form:has(input[value="+a+"])');");
await go(N);check(await ev("return document.querySelectorAll('tbody tr').length===8&&[...document.querySelectorAll('tbody tr')].every(r=>/Ficticia/.test(r.textContent));"),'Las ocho aparecen marcadas como ficticias');await foto('radian-fic-monitor');
await abrir('FE-1001');check(/no se envía nada a la DIAN/.test(await texto('.cn-simulacion'))&&await hay('Acuse')&&!await hay('Recibo')&&!await hay('Aceptar'),'Empieza por el acuse y avisa que es simulación');
await simular(F('Acuse'),'Acuse de recibo');check(await hay('Recibo')&&!await hay('Aceptar')&&!await hay('Reclamar'),'Después del acuse sigue el recibo');
await simular(F('Recibo'),'Recibo del bien');check(await hay('Aceptar')&&await hay('Reclamar'),'Después se acepta o se reclama');await foto('radian-fic-decision');
await simular(F('Aceptar'),'Aceptación expresa');check(!await hay('Aceptar')&&!await hay('Reclamar'),'Aceptada queda cerrada');await foto('radian-fic-aceptada');
await clic(F('Reiniciar'));await until("return /reiniciada/.test(document.querySelector('.alert-success')?.textContent||'');");check(await hay('Acuse')&&!await hay('Reiniciar'),'Se puede empezar de nuevo');
await abrir('MB-154');await simular(F('Acuse'),'Acuse');await simular(F('Recibo'),'Recibo');await ev("document.querySelector('.cn-simulacion details').open=true;document.querySelector('[name=motivo]').value='Servicio no prestado';document.querySelector('[name=nota]').value='Faltó un monitor';");await simular(F('Reclamar'),'Reclamo');check(/Servicio no prestado. Faltó un monitor/.test(await texto('.cn-simulacion')),'El reclamo guarda motivo y explicación');
await go(N);check(/Reclamo \(simulado\)/.test(await texto('tbody')),'El monitor muestra el último evento');
for(const [n,m] of [['OX-778',/por revisar/],['PP-92',/por revisar/],['NC-15',/notas no llevan/]]){await abrir(n);check(!await hay('Acuse')&&m.test(await texto('.cn-simulacion')),n+' no admite eventos y dice por qué');}
await ancho(390,844,true);await abrir('MB-154');check(!await ancha(),'Móvil sin desbordes');

check(errors.length===0,'Sin errores de JavaScript '+errors.join(' | '));console.log(ok+' correctas, '+mal+' fallas');socket.close();process.exitCode=mal?1:0;
})().catch(e=>{console.error(e);process.exitCode=1;});
