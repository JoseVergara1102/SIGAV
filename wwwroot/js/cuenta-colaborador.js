(() => {
    const cuenta = document.getElementById('UsuarioId');
    const numero = document.getElementById('NumeroIdentificacion');
    const tipo = document.getElementById('TipoIdentificacionId');
    if (!cuenta || !numero || !tipo) return;
    let timer, request, revision = 0;
    const estado = document.createElement('div');
    estado.className = 'form-text';
    estado.setAttribute('aria-live', 'polite');
    cuenta.after(estado);
    function actualizar() {
        clearTimeout(timer);
        request?.abort();
        const actual = ++revision;
        const seleccion = cuenta.value;
        cuenta.replaceChildren(new Option('Vincular cuenta más adelante', ''));
        estado.textContent = '';
        if (!numero.value.trim() || !tipo.value) return;
        timer = setTimeout(async () => {
            request = new AbortController();
            const url = new URL(cuenta.dataset.cuentasUrl, location.origin);
            url.search = new URLSearchParams({tipoIdentificacionId: tipo.value,
                numeroIdentificacion: numero.value.trim(), empleadoId: document.getElementById('Id').value || '0'});
            estado.textContent = 'Buscando cuenta del colaborador…';
            try {
                const response = await fetch(url, {signal: request.signal, cache: 'no-store'});
                if (!response.ok) throw new Error();
                const cuentas = await response.json();
                if (actual !== revision) return;
                for (const usuario of cuentas) cuenta.add(new Option(usuario.nombre, usuario.id));
                if (cuentas.some(usuario => String(usuario.id) === seleccion)) cuenta.value = seleccion;
                else if (cuentas.length === 1) cuenta.value = String(cuentas[0].id);
                estado.textContent = cuentas.length === 1 ? 'Cuenta con la misma identificación seleccionada. Revisa y guarda para vincularla.' : cuentas.length ? 'Hay varias cuentas con esta identificación. Selecciona la que corresponda.' : 'No hay una cuenta disponible con esta identificación. Puedes vincularla más adelante.';
            } catch (error) {
                if (actual === revision && error.name !== 'AbortError') estado.textContent = 'No se pudo consultar la cuenta. Vuelve a cambiar la identificación para reintentar.';
            }
        }, 300);
    }
    numero.addEventListener('input', actualizar);
    tipo.addEventListener('change', actualizar);
})();
