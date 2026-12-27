(() => {
  'use strict';
  function related(form, parentSelector, childSelector, attribute) {
    const parent = form.querySelector(parentSelector), child = form.querySelector(childSelector);
    if (!parent || !child) return;
    const options = [...child.options].map(o => o.cloneNode(true));
    function refresh() {
      const value = child.value;
      const filtered = options.filter(o => !o.value || o.dataset[attribute] === parent.value).map(o => o.cloneNode(true));
      child.replaceChildren(...filtered);
      if (filtered.some(o => o.value === value)) child.value = value;
      else child.value = filtered.some(o => !o.value) ? '' : filtered[0]?.value || '';
    }
    parent.addEventListener('change', refresh); refresh();
  }
  function initializeForms() {
  document.querySelectorAll('[data-ticket-form]:not([data-ticket-ready])').forEach(form => {
    form.dataset.ticketReady = 'true';
    related(form, '[data-ticket-area]', '[data-ticket-category]', 'area');
    related(form, '[data-ticket-area]', '[data-ticket-agent]', 'area');
    related(form, '[data-ticket-sede]', '[data-ticket-dependencia]', 'sede');
    if (!form.hasAttribute('data-ticket-solicitud')) return;
    const area = form.querySelector('[data-ticket-area]');
    const categoria = form.querySelector('[data-ticket-category]');
    const sede = form.querySelector('[data-ticket-sede]');
    const dependencia = form.querySelector('[data-ticket-dependencia]');
    function contexto() {
      const a = area.selectedOptions[0];
      const th = a?.dataset.codigo === 'TH';
      const automatico = ['TH', 'SIS'].includes(a?.dataset.codigo) || (['MNT', 'BIO', 'CAL'].includes(a?.dataset.codigo) && !!a?.dataset.dependencia);
      if (automatico) {
        sede.value = a.dataset.sede || '';
        sede.dispatchEvent(new Event('change'));
        dependencia.value = a.dataset.dependencia || '';
      }
      sede.disabled = automatico;
      dependencia.disabled = automatico;
      form.querySelector('[data-ticket-dependencia-ayuda]').textContent = automatico
        ? (a.dataset.dependencia ? 'La dependencia y la sede corresponden al área de atención seleccionada.' : 'El área necesita una dependencia vinculada en Configuración / Mesa de servicio.')
        : 'Selecciona la sede y dependencia de atención.';
      form.querySelector('[data-ticket-referencia]').hidden = th;
      const tecnica = ['MNT', 'BIO'].includes(a?.dataset.codigo);
      const lugar = form.querySelector('[data-ticket-lugar]');
      if (lugar) { lugar.hidden = !tecnica; const campo = lugar.querySelector('input'); campo.disabled = !tecnica; campo.required = tecnica; }
      const c = categoria.selectedOptions[0];
      form.querySelector('[data-ticket-contexto]').hidden = !th;
      form.querySelector('[data-ticket-ayuda]').textContent = c?.dataset.ayuda || 'Selecciona el servicio laboral que necesitas.';
      form.querySelector('[data-ticket-contexto-titulo]').textContent = c?.value ? c.textContent : 'Solicitud de Talento Humano';
      form.querySelectorAll('[data-ticket-campo]').forEach(bloque => {
        const visible = th && c?.dataset[bloque.dataset.ticketCampo] === 'true';
        bloque.hidden = !visible;
        bloque.querySelectorAll('input').forEach(input => { input.disabled = !visible; input.required = visible && bloque.dataset.ticketCampo !== 'documento'; });
      });
      const titulo = form.querySelector('[name="Entrada.Titulo"]');
      titulo.placeholder = ({ TH: 'Ejemplo: solicitud de certificado laboral', MNT: 'Ejemplo: fuga de agua en el baño de hospitalización', BIO: 'Ejemplo: el monitor de signos vitales no enciende' })[a?.dataset.codigo] || 'Ejemplo: no puedo ingresar al aplicativo de citas';
    }
    area.addEventListener('change', contexto);
    categoria.addEventListener('change', contexto);
    contexto();
  });
  }
  initializeForms();
  document.addEventListener('sigav:content-updated', initializeForms);
})();

// Los cálculos definitivos y el acceso a los casos siempre se validan en el servidor.
(() => {
  'use strict';
  function initialize() {
    document.querySelectorAll('[data-ticket-evaluacion]:not([data-initialized])').forEach(status => {
      status.dataset.initialized = 'true';
      const form = status.closest('form');
      const field = name => form.querySelector(`[name="Entrada.${name}"]`);
      const automatic = status.hasAttribute('data-automatico');
      const resultField = name => form.querySelector(`[data-service-result="${name}"]`);
      const duration = minutes => minutes < 60 ? `${minutes} min` : minutes % 1440 === 0 ? `${minutes / 1440} días` : minutes % 60 === 0 ? `${minutes / 60} h` : `${Math.floor(minutes / 60)} h ${minutes % 60} min`;
      const date = value => new Intl.DateTimeFormat('es-CO',{timeZone:'America/Bogota',day:'2-digit',month:'short',hour:'2-digit',minute:'2-digit'}).format(new Date(value));
      function clearResults(message) {
        if (!automatic) return;
        ['urgencia','prioridad','respuesta','resolucion'].forEach(name => { resultField(name).textContent = message; });
        ['respuestaFecha','resolucionFecha'].forEach(name => { resultField(name).textContent = ''; });
        field('PrioridadId').value = '0';
      }
      let request, revision = 0;
      async function evaluate() {
        request?.abort(); const current = ++revision;
        const area = field('AreaId').value, category = field('CategoriaId').value, priority = field('PrioridadId').value;
        status.textContent = ''; status.classList.remove('text-danger');
        const situation = field('SituacionServicio')?.value;
        if (!area || !category || (automatic ? !situation : !priority)) {
          clearResults('Por calcular');
          if (automatic) status.textContent = 'Selecciona el área, el servicio y su estado para calcular la atención.';
          return;
        }
        clearResults('Calculando…');
        status.textContent = 'Consultando el acuerdo de atención…';
        request = new AbortController();
        const url = new URL(status.dataset.evaluarUrl, location.origin);
        url.search = new URLSearchParams({areaId:area,categoriaId:category,prioridadId:priority,impacto:field('Impacto').value,urgencia:field('Urgencia').value,riesgo:field('RiesgoAsistencial').checked});
        if (automatic) {
          url.searchParams.set('situacionServicio',situation);
          url.searchParams.set('alternativaDisponible',field('AlternativaDisponible').checked);
          if(field('TipoSolicitudId').value)url.searchParams.set('tipoSolicitudId',field('TipoSolicitudId').value);
        }
        try {
          const response = await fetch(url, {signal:request.signal,cache:'no-store',headers:{Accept:'application/json'}});
          if (response.redirected) { location.assign(response.url); return; }
          const result = await response.json();
          if (current !== revision) return;
          if (!response.ok) throw new Error(result.title || 'No se pudo consultar el acuerdo de servicio.');
          if (automatic) {
            field('PrioridadId').value = result.prioridadId;
            field('Urgencia').value = result.urgencia;
            resultField('urgencia').textContent = ['','Baja','Media','Alta'][result.urgencia];
            resultField('prioridad').textContent = result.prioridad;
            resultField('respuesta').textContent = duration(result.respuestaMinutos);
            resultField('resolucion').textContent = duration(result.resolucionMinutos);
            resultField('respuestaFecha').textContent = `Hasta ${date(result.respuestaEstimada)}`;
            resultField('resolucionFecha').textContent = `Hasta ${date(result.resolucionEstimada)}`;
            status.textContent = `Urgencia ${['','baja','media','alta'][result.urgencia]}, prioridad ${result.prioridad}. Primera respuesta: ${duration(result.respuestaMinutos)}. Solución: ${duration(result.resolucionMinutos)}. ${result.motivo}`;
            return;
          }
          status.textContent = `${result.calculada ? 'Prioridad calculada' : 'Prioridad'}: ${result.prioridad}. Primera respuesta: ${result.respuestaMinutos} min. Meta de solución: ${result.resolucionMinutos} min.`;
        } catch (error) {
          if (error.name !== 'AbortError' && current === revision) { clearResults('No disponible');status.textContent = error.message || 'No se pudo consultar el acuerdo de servicio.'; status.classList.add('text-danger'); }
        }
      }
      ['AreaId','CategoriaId','PrioridadId','Impacto','Urgencia','RiesgoAsistencial','SituacionServicio','AlternativaDisponible','TipoSolicitudId'].forEach(name => field(name)?.addEventListener('change', evaluate));
      evaluate();
    });
    document.querySelectorAll('[data-ticket-relacion]:not([data-initialized])').forEach(form => {
      form.dataset.initialized = 'true';
      const input=form.querySelector('[data-relacion-buscar]'), select=form.querySelector('[data-relacion-resultados]'), status=form.querySelector('[data-relacion-status]');
      let timer, request, revision=0;
      input.addEventListener('input', () => {
        clearTimeout(timer);request?.abort();const current=++revision;
        select.replaceChildren(new Option('Escribe al menos dos caracteres',''));status.textContent='';
        if(input.value.trim().length<2)return;
        timer=setTimeout(async()=>{
          request=new AbortController();const url=new URL(form.dataset.buscarUrl,location.origin);
          url.search=new URLSearchParams({id:form.dataset.ticketId,buscar:input.value.trim()});
          try{
            const response=await fetch(url,{signal:request.signal,cache:'no-store',headers:{Accept:'application/json'}});
            if(response.redirected){location.assign(response.url);return;}
            const items=await response.json();if(current!==revision)return;
            if(!response.ok)throw new Error(items.title||'No se pudo buscar el caso.');
            select.replaceChildren(new Option(items.length?'Selecciona un caso':'Sin casos disponibles',''),...items.map(item=>new Option(item.texto,item.id)));
            status.textContent=`${items.length} resultados autorizados.`;
          }catch(error){if(error.name!=='AbortError'&&current===revision)status.textContent='No se pudo completar la búsqueda.';}
        },300);
      });
    });
  }
  initialize();document.addEventListener('sigav:content-updated',initialize);
})();
