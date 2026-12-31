const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const carpeta=path.resolve('artifacts/contabilidad-interfaz');fs.mkdirSync(carpeta,{recursive:true});const pausa=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-debugging-address=127.0.0.1','--remote-debugging-port=9240','--user-data-dir='+path.join(carpeta,'perfil-'+Date.now()),'about:blank'],{windowsHide:true,stdio:'ignore'});
 try{
  let disponible=false;for(let n=0;n<100;n++){try{const r=await fetch('http://127.0.0.1:9240/json/list');if(r.ok&&fs.existsSync(path.join(carpeta,'sesion.json'))){disponible=true;break;}}catch{}await pausa(100);}
  if(!disponible)throw Error('Inicia primero ContabilidadTests con --interfaz.');
  const prueba=spawn(process.execPath,[path.resolve('Tests/Contabilidad/'+(process.argv.includes('--radian-eventos')?'InterfazRadianEventos':process.argv.includes('--radian')?'InterfazRadian':process.argv.includes('--pagos')?'InterfazPagos':process.argv.includes('--nomina')?'InterfazNomina':'Interfaz')+'.cjs')],{windowsHide:true,stdio:'inherit'});process.exitCode=await new Promise((r,j)=>{prueba.once('error',j);prueba.once('exit',code=>r(code??1));});
 }finally{chrome.kill();fs.writeFileSync(path.join(carpeta,'detener'),'fin');}
})().catch(e=>{console.error(e);process.exitCode=1;});
