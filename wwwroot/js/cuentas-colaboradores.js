(() => {
    'use strict';
    const form = document.getElementById('cuentasColaboradores');
    if (!form) return;
    const $ = selector => form.querySelector(selector);
    const filas = [...form.querySelectorAll('tbody tr')], todos = $('[data-todos]'), lote = $('[data-crear-lote]'), aplicar = $('[data-aplicar-rol]'), pausa = $('[data-pausar]');
    const estado = $('[data-estado]'), barra = $('[role=progressbar]'), maximo = Number(form.dataset.lote) || 10;
    let ocupado = false, pausado = false;
    const casilla = fila => fila.querySelector('[data-elegir]');
    const elegidas = () => filas.filter(fila => casilla(fila)?.checked);
    function refrescar() {
        const cantidad = elegidas().length, disponibles = filas.filter(casilla).length;
        if (lote) { lote.disabled = ocupado || !cantidad; lote.textContent = cantidad ? `Crear ${cantidad} usuario${cantidad === 1 ? '' : 's'}` : 'Crear usuarios seleccionados'; }
        if (aplicar) aplicar.disabled = ocupado || !cantidad;
        if (todos) { todos.checked = cantidad > 0 && cantidad === disponibles; todos.indeterminate = cantidad > 0 && cantidad < disponibles; todos.disabled = ocupado || !disponibles; }
        filas.forEach(fila => fila.querySelectorAll('input,select,button').forEach(control => { control.disabled = ocupado; }));
    }
    function mostrar(fila, resultado) {
        const listo = ['Creado', 'Vinculado', 'Omitido'].includes(resultado.estado), celda = fila.querySelector('[data-accion]');
        celda.querySelector('small')?.remove();
        const nota = document.createElement('small');
        nota.className = listo ? 'text-success-emphasis' : 'd-block text-danger';
        nota.textContent = resultado.mensaje;
        if (listo) {
            casilla(fila)?.remove();
            const usuario = fila.querySelector('[data-usuario]');
            if (usuario) { const texto = document.createElement('strong'); texto.textContent = resultado.usuario || usuario.value; usuario.replaceWith(texto); }
            const rol = fila.querySelector('[data-rol]');
            if (rol) rol.replaceWith(rol.selectedOptions[0]?.textContent || '');
            celda.replaceChildren(nota);
        } else celda.append(nota);
        return listo;
    }
    async function enviar(grupo) {
        const body = new FormData();
        body.append('__RequestVerificationToken', $('[name=__RequestVerificationToken]').value);
        grupo.forEach((fila, i) => {
            const campos = { Id: fila.dataset.id, Version: fila.dataset.version, Usuario: fila.querySelector('[data-usuario]')?.value.trim() || '', RolId: fila.querySelector('[data-rol]')?.value || '0', Vincular: fila.dataset.vincular };
            for (const [nombre, valor] of Object.entries(campos)) body.append(`cuentasNuevas[${i}].${nombre}`, valor);
        });
        const response = await fetch(form.action, { method: 'POST', body, headers: { Accept: 'application/json' } });
        if (response.redirected || !(response.headers.get('content-type') || '').includes('json')) throw Error('La sesión o los permisos cambiaron. Recarga la página para continuar.');
        const datos = await response.json();
        if (!response.ok) throw Error(datos.mensaje || 'No se pudieron crear las cuentas. Puedes reintentar sin duplicarlas.');
        return datos.filas;
    }
    async function procesar(lista) {
        if (ocupado || !lista.length) return;
        const invalida = lista.find(fila => { const campo = fila.querySelector('[data-usuario]'); return campo && campo.value.trim() && !campo.checkValidity(); });
        if (invalida) { invalida.querySelector('[data-usuario]').reportValidity(); return; }
        ocupado = true; pausado = false; refrescar();
        const total = lista.length; let hechas = 0, correctas = 0;
        const varias = total > 1;
        barra.hidden = !varias; if (varias && pausa) { pausa.hidden = false; pausa.disabled = false; }
        try {
            for (let i = 0; i < total && !pausado; i += maximo) {
                const grupo = lista.slice(i, i + maximo);
                estado.textContent = `Procesando ${hechas} de ${total}…`;
                for (const resultado of await enviar(grupo)) {
                    const fila = grupo.find(item => Number(item.dataset.id) === resultado.colaboradorId);
                    if (fila && mostrar(fila, resultado)) correctas++;
                    hechas++;
                }
                const avance = Math.round(hechas * 100 / total);
                barra.setAttribute('aria-valuenow', avance); barra.firstElementChild.style.width = avance + '%';
            }
            const pendientes = hechas - correctas;
            estado.textContent = `${pausado && hechas < total ? 'En pausa' : 'Listo'}: ${correctas} de ${total} completados${pendientes ? `; ${pendientes} por revisar en la lista` : ''}.`;
        } catch (error) { estado.textContent = `${error.message} Completados: ${correctas} de ${total}.`; }
        finally { ocupado = false; if (pausa) pausa.hidden = true; refrescar(); }
    }
    form.addEventListener('submit', event => event.preventDefault());
    form.addEventListener('change', event => {
        if (event.target === todos) filas.forEach(fila => { const c = casilla(fila); if (c) c.checked = todos.checked; });
        refrescar();
    });
    form.addEventListener('input', event => { if (event.target.matches('[data-usuario]')) event.target.value = event.target.value.toUpperCase(); });
    form.addEventListener('click', event => {
        const boton = event.target.closest('button'); if (!boton) return;
        if (boton.matches('[data-crear]')) procesar([boton.closest('tr')]);
        else if (boton === aplicar) { const rol = document.getElementById('rolMasivo').value; elegidas().forEach(fila => { fila.querySelector('[data-rol]').value = rol; }); estado.textContent = `Rol aplicado a ${elegidas().length} colaboradores.`; }
        else if (boton === pausa) { pausado = true; pausa.disabled = true; }
        else if (boton === lote && confirm(`¿Crear ${elegidas().length} usuarios? La contraseña inicial de cada uno será su cédula.`)) procesar(elegidas());
    });
    refrescar();
})();
