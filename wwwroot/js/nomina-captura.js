// Captura de novedades: agrega conceptos y marca al instante los valores que se cambian. La ventana se carga después, por eso usa delegación.
(() => {
    'use strict';
    document.addEventListener('click', evento => {
        const agregar = evento.target.closest('[data-captura-agregar]'), quitar = evento.target.closest('[data-captura-quitar]');
        if (agregar) {
            const grupo = agregar.closest('section'), cuerpo = grupo.querySelector('tbody');
            cuerpo.append(grupo.querySelector('template').content.cloneNode(true)); cuerpo.lastElementChild.querySelector('select').focus();
        }
        if (quitar) quitar.closest('tr').remove();
    });
    document.addEventListener('input', evento => {
        const valor = evento.target; if (!valor.matches?.('[data-captura] input[data-original]')) return;
        valor.closest('td').classList.toggle('valor-manual', valor.dataset.manual === '1' || valor.value !== valor.dataset.original);
    });
})();
