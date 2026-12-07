(()=>{
 'use strict';
 const topics=()=>Array.from(document.querySelectorAll('.doc-topic'));
 let printing=false,previous;
 function openTopic(topic){
  if(!topic?.classList.contains('doc-topic'))return;
  if(!printing)for(const other of topics())if(other!==topic)other.open=false;
  topic.open=true;
 }
 // El atributo name aplica exclusión nativa; el evento cubre navegadores anteriores.
 for(const topic of topics())topic.addEventListener('toggle',()=>{if(topic.open&&!printing)openTopic(topic);});
 document.querySelector('[data-doc-collapse]')?.addEventListener('click',()=>topics().forEach(t=>t.open=false));
 document.querySelector('.doc-index')?.addEventListener('click',event=>{const a=event.target.closest('a[href^="#"]');if(a)openTopic(document.getElementById(a.hash.slice(1)));});
 document.querySelector('[data-doc-print]')?.addEventListener('click',()=>window.print());
 window.addEventListener('beforeprint',()=>{
  if(printing)return;
  printing=true;previous=topics().map(t=>[t,t.open,t.getAttribute('name')]);
  for(const [t]of previous)t.removeAttribute('name');
  for(const [t]of previous)t.open=true;
 });
 window.addEventListener('afterprint',()=>{
  if(!previous)return;
  for(const [t]of previous)t.open=false;
  for(const [t,,name]of previous)if(name!==null)t.setAttribute('name',name);
  const selected=previous.find(([,open])=>open);if(selected)selected[0].open=true;
  previous=undefined;printing=false;
 });
 const openHash=()=>{let id;try{id=decodeURIComponent(location.hash.slice(1));}catch{return;}if(id)openTopic(document.getElementById(id));};
 openHash();window.addEventListener('hashchange',openHash);
})();