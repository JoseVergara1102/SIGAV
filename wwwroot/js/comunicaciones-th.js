(() => {
    const form = document.getElementById('comunicacion-form');
    if (!form) return;
    const plantillas = JSON.parse(document.getElementById('plantillas-comunicacion').textContent);
    const tipo = document.getElementById('comunicacion-tipo');
    const grupo = document.getElementById('comunicacion-grupo');
    const adjunto = form.querySelector('[name="Adjunto"]');
    function actualizar() {
        const plantilla = plantillas.find(p => p.Codigo === tipo.value);
        if (plantilla.Individual) grupo.checked = false;
        grupo.disabled = plantilla.Individual;
        document.getElementById('opcion-grupo').hidden = plantilla.Individual;
        document.getElementById('destino-individual').hidden = grupo.checked;
        document.getElementById('destino-grupo').hidden = !grupo.checked;
        adjunto.disabled = grupo.checked;
        if (grupo.checked) adjunto.value = '';
    }
    document.getElementById('cargar-plantilla').addEventListener('click', () => {
        if (!window.confirm('¿Sustituir el asunto y el mensaje por la plantilla seleccionada?')) return;
        const p = plantillas.find(p => p.Codigo === tipo.value);
        form.querySelector('[name="Asunto"]').value = p.Asunto;
        form.querySelector('[name="Cuerpo"]').value = p.Cuerpo;
    });
    tipo.addEventListener('change', actualizar);
    grupo.addEventListener('change', actualizar);
    actualizar();
})();
