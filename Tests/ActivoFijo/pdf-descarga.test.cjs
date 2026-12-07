const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('wwwroot/js/reportes.js', 'utf8');

async function scenario(response, disabled = false) {
    let handler, message, timer;
    const downloads = [], requests = [], revoked = [];
    const button = { disabled, textContent: 'Imprimir / guardar PDF', addEventListener: (_, fn) => { handler = fn; } };
    const document = {
        querySelectorAll: () => [button],
        querySelector: selector => selector === '.report-tools' ? { after: node => { message = node; } } : message,
        createElement: tag => tag === 'a'
            ? { click() { downloads.push({ name: this.download, url: this.href }); }, remove() {} }
            : { dataset: {}, setAttribute() {}, textContent: '' },
        body: { append() {} }
    };
    class DownloadURL extends URL {
        static createObjectURL() { return 'blob:pdf'; }
        static revokeObjectURL(url) { revoked.push(url); }
    }
    vm.runInNewContext(source, {
        document, URL: DownloadURL, location: { href: 'http://localhost/ActivoFijo/PlanCoordinador/Imprimir?anio=2026&mes=12' },
        fetch: async (url, options) => { requests.push({ url: url.toString(), options }); if (response instanceof Error) throw response; return response; },
        setTimeout: fn => { timer = fn; }
    });
    await handler({ currentTarget: button });
    return { button, message, downloads, requests, timer, revoked };
}

(async () => {
    const valid = await scenario(new Response(new Blob(['%PDF-1.7 prueba']), {
        headers: { 'Content-Type': 'application/pdf', 'Content-Disposition': 'attachment; filename=Plan-Trabajo-Sistemas-2026-12.pdf' }
    }));
    assert.equal(valid.downloads[0].name, 'Plan-Trabajo-Sistemas-2026-12.pdf');
    const url = new URL(valid.requests[0].url);
    for (const [key, value] of Object.entries({ anio: '2026', mes: '12', pdf: '1', descargar: '1' })) assert.equal(url.searchParams.get(key), value);
    assert.equal(valid.requests[0].options.credentials, 'same-origin');
    assert.equal(valid.button.disabled, false);
    assert.equal(valid.button.textContent, 'Imprimir / guardar PDF');
    valid.timer(); assert.deepEqual(valid.revoked, ['blob:pdf']);
    console.log('OK: descarga PDF con nombre, período, sesión y botón reutilizable');
    for (const response of [
        new Response('El generador no está disponible.', { status: 503, headers: { 'Content-Type': 'text/plain' } }),
        new Response('<html>Inicio de sesión</html>', { headers: { 'Content-Type': 'text/html' } }),
        new Response('HTML incorrectamente etiquetado', { headers: { 'Content-Type': 'application/pdf' } }),
        new Error('Fallo de conexión')
    ]) {
        const result = await scenario(response);
        assert.equal(result.downloads.length, 0);
        assert.equal(result.button.disabled, false);
        assert.ok(result.message.textContent.length > 0);
    }
    console.log('OK: errores del servidor, sesión vencida, PDF inválido y fallos de red permiten reintentar');
    const busy = await scenario(null, true);
    assert.equal(busy.requests.length, 0);
    console.log('OK: doble pulsación no duplica la generación');
})().catch(error => { console.error(error); process.exitCode = 1; });
