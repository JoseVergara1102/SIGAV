// Cuenta los días hábiles entre el inicio y el último día de descanso mientras se llena el formulario. El servidor los vuelve a calcular al guardar.
(() => {
    'use strict';
    for (const datos of document.querySelectorAll('[data-vacaciones-calendario]')) {
        const form = datos.closest('form'); if (!form) continue;
        const libres = new Set(JSON.parse(datos.textContent)), campo = n => form.querySelector(`[name$="${n}"]:not([name*="Causacion"])`);
        const inicio = campo('Inicio'), fin = campo('Fin'), reintegro = campo('Reintegro'), sabado = form.querySelector('[type=checkbox][name$="SabadoLaboral"]');
        const dias = form.querySelector('[data-vacaciones-dias]'), resumen = form.querySelector('[data-vacaciones-resumen]');
        if (!inicio || !fin || !reintegro || !sabado || !dias) continue;
        const fecha = t => { const d = /^\d{4}-\d\d-\d\d$/.test(t) ? new Date(t + 'T00:00:00Z') : null; return d && d.getUTCFullYear() >= 2000 && d.getUTCFullYear() <= 2100 ? d : null; };
        const texto = d => d.toISOString().slice(0, 10), sumar = d => new Date(d.getTime() + 864e5);
        const habil = d => d.getUTCDay() !== 0 && (sabado.checked || d.getUTCDay() !== 6) && !libres.has(texto(d));
        const calcular = cambiarReintegro => {
            const a = fecha(inicio.value), b = fecha(fin.value); dias.textContent = '–'; resumen.textContent = '';
            if (!a || !b) return; if (b < a) { resumen.textContent = 'El último día de descanso debe ser igual o posterior al inicio.'; return; } if (b - a > 800 * 864e5) return;
            let n = 0, domingos = 0, sabados = 0, festivos = 0;
            for (let d = a; d <= b; d = sumar(d)) { if (d.getUTCDay() === 0) domingos++; else if (libres.has(texto(d))) festivos++; else if (habil(d)) n++; else sabados++; }
            dias.textContent = n; if (cambiarReintegro) { let r = sumar(b); while (!habil(r)) r = sumar(r); reintegro.value = texto(r); }
            const fuera = [[domingos, 'domingo'], [sabados, 'sábado'], [festivos, 'festivo']].filter(x => x[0]).map(x => `${x[0]} ${x[1]}${x[0] === 1 ? '' : 's'}`), total = n + domingos + sabados + festivos;
            resumen.textContent = `${total} ${total === 1 ? 'día' : 'días'} de calendario${fuera.length ? '; no se cuentan ' + fuera.join(', ') : ''}.`;
        };
        for (const c of [inicio, fin, sabado]) c.addEventListener('change', () => calcular(true));
        calcular(false);
    }
})();
