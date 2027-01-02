// Abre el resumen de un registro en una ventana flotante. Usa delegación: los listados se reemplazan al filtrar.
(() => {
    'use strict';
    const modal = document.getElementById('fichaRapidaModal');
    if (!modal || !window.bootstrap) return;
    const contenido = modal.querySelector('.modal-content'), ventana = bootstrap.Modal.getOrCreateInstance(modal);
    let pedido, disparador;
    function mensaje(titulo, texto) {
        contenido.innerHTML = '<div class="modal-header"><h2 class="modal-title fs-5" id="fichaRapidaTitulo"></h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button></div><div class="modal-body"><p class="mb-0" role="status"></p></div>';
        contenido.querySelector('h2').textContent = titulo; contenido.querySelector('p').textContent = texto;
    }
    document.addEventListener('click', async evento => {
        const origen = evento.target.closest('[data-ficha]');
        // Ctrl, Mayús o el botón central conservan el comportamiento normal del enlace.
        if (!origen || evento.defaultPrevented || evento.button !== 0 || evento.ctrlKey || evento.metaKey || evento.shiftKey) return;
        evento.preventDefault(); if (!modal.contains(origen)) { disparador = origen; mensaje('Cargando…', 'Consultando la información.'); }
        ventana.show(origen); cargar(origen.dataset.ficha);
    });
    // Los formularios marcados se envían sin salir de la ventana: la respuesta es su nuevo contenido.
    document.addEventListener('submit', evento => {
        const formulario = evento.target;
        if (!modal.contains(formulario) || !formulario.matches('[data-ficha-form]') || evento.defaultPrevented) return;
        evento.preventDefault(); if (modal.hasAttribute('aria-busy')) return;
        const datos = new FormData(formulario), url = new URL(formulario.action, location.href);
        if (formulario.method === 'post') { cargar(url, { method: 'POST', body: datos }); return; }
        url.search = new URLSearchParams([...datos].filter(([, valor]) => valor !== '')); cargar(url);
    });
    document.addEventListener('change', evento => {
        if (modal.contains(evento.target) && evento.target.matches('[data-ficha-cambio]')) evento.target.form?.requestSubmit();
    });
    async function cargar(url, opciones) {
        pedido?.abort(); const actual = pedido = new AbortController(); modal.setAttribute('aria-busy', 'true');
        try {
            const respuesta = await fetch(url, { ...opciones, headers: { 'X-Requested-With': 'XMLHttpRequest' }, signal: actual.signal });
            if (respuesta.redirected || respuesta.status === 401) { location.reload(); return; }
            if (!respuesta.ok) throw new Error(String(respuesta.status));
            const html = await respuesta.text(); if (actual !== pedido) return;
            const foco = modal.contains(document.activeElement) && document.activeElement.id; contenido.innerHTML = html; if (foco) document.getElementById(foco)?.focus(); if (!modal.contains(document.activeElement)) modal.focus();
        } catch (error) {
            if (error.name === 'AbortError') return;
            mensaje('No se pudo abrir la ficha', error.message === '404' ? 'El registro ya no existe. Actualiza el listado.' : error.message === '403' ? 'No tienes permiso para consultar este registro.' : 'Revisa la conexión e inténtalo de nuevo.');
        } finally { if (actual === pedido) modal.removeAttribute('aria-busy'); }
    }
    // Si la ventana guardó un dato que muestra el listado, este se actualiza al cerrarla.
    modal.addEventListener('hidden.bs.modal', () => { pedido?.abort(); if (contenido.querySelector('[data-ficha-recargar]')) { location.reload(); return; } contenido.replaceChildren(); disparador?.isConnected && disparador.focus(); disparador = undefined; });
})();
