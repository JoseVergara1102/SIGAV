(() => {
 'use strict';
 const root=document.querySelector('[data-lector-activo]');if(!root)return;
 const video=root.querySelector('video'),estado=root.querySelector('[data-estado-lector]'),iniciar=root.querySelector('[data-iniciar-lector]'),detener=root.querySelector('[data-detener-lector]');
 let stream=null,activo=false,frame=null;
 function parar(){activo=false;if(frame)cancelAnimationFrame(frame);stream?.getTracks().forEach(t=>t.stop());stream=null;video.srcObject=null;video.hidden=true;detener.hidden=true;iniciar.disabled=false;}
 detener.addEventListener('click',()=>{parar();estado.textContent='Cámara detenida.';});
 iniciar.addEventListener('click',async()=>{
  if(!window.isSecureContext||!navigator.mediaDevices?.getUserMedia){estado.textContent='Para usar la cámara abre el sistema mediante HTTPS. Puedes escribir el código del activo.';return;}
  if(!('BarcodeDetector' in window)){estado.textContent='Este navegador no dispone de lectura de códigos. Escribe el código o utiliza un lector conectado.';return;}
  try{iniciar.disabled=true;const formatos=await BarcodeDetector.getSupportedFormats();if(!formatos.includes('code_39'))throw Error('formato');const detector=new BarcodeDetector({formats:['code_39']});stream=await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'}},audio:false});video.srcObject=stream;video.hidden=false;detener.hidden=false;await video.play();activo=true;estado.textContent='Apunta la cámara al código de barras de la etiqueta.';
   const leer=async()=>{if(!activo)return;try{const resultados=await detector.detect(video);const encontrado=resultados.find(r=>/^SIS-[A-Z0-9-]+$/i.test(r.rawValue));if(encontrado){root.querySelector('input[name="codigo"]').value=encontrado.rawValue.toUpperCase();parar();root.querySelector('form').requestSubmit();return;}}catch{}if(activo)frame=requestAnimationFrame(leer);};leer();
  }catch{parar();estado.textContent='No se pudo iniciar la lectura. Revisa el permiso de cámara o escribe el código de la etiqueta.';}
 });
 window.addEventListener('pagehide',parar);document.addEventListener('visibilitychange',()=>{if(document.hidden)parar();});
})();
