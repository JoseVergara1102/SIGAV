const fs = require('node:fs');
const path = require('node:path');
const output = path.resolve('artifacts/calidad-integral');
const session = JSON.parse(fs.readFileSync(path.join(output, 'sesion.json'), 'utf8'));
const cdp = process.argv[2] || 'http://127.0.0.1:9336';
const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
    let ws, send;
    try {
        const targets = await (await fetch(cdp + '/json/list')).json();
        const target = targets.find(t => t.type === 'page');
        if (!target) throw new Error('No hay página de pruebas de Chrome.');
        ws = new WebSocket(target.webSocketDebuggerUrl);
        await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
        let id = 0; const pending = new Map(); const errors = [];
        ws.onmessage = ({ data }) => {
            const message = JSON.parse(data);
            if (message.id) {
                const request = pending.get(message.id);
                if (request) { pending.delete(message.id); message.error ? request.reject(new Error(message.error.message)) : request.resolve(message.result); }
            }
            if (message.method === 'Runtime.exceptionThrown') errors.push(message.params.exceptionDetails.exception?.description || message.params.exceptionDetails.text);
        };
        send = (method, params = {}) => new Promise((resolve, reject) => { const key = ++id; pending.set(key, { resolve, reject }); ws.send(JSON.stringify({ id: key, method, params })); });
        async function evaluate(expression) {
            const result = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
            if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
            return result.result.value;
        }
        const check = (ok, text) => { if (!ok) throw new Error(text); console.log('OK: ' + text); };
        async function until(expression) {
            for (let n = 0; n < 180; n++) { if (await evaluate(expression)) return; await pause(100); }
            throw new Error('Tiempo agotado: ' + expression);
        }
        async function go(route) {
            await send('Page.navigate', { url: session.baseUrl + route });
            await until('document.readyState === "complete" && location.pathname === ' + JSON.stringify(new URL(route, session.baseUrl).pathname));
            await pause(200);
        }
        async function capture(name) {
            const metrics = await send('Page.getLayoutMetrics');
            const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width: metrics.cssLayoutViewport.clientWidth, height: Math.min(2200, metrics.cssContentSize.height), scale: 1 } });
            fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
        }
        await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
        await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });
        await go('/Cuenta/Login');
        await evaluate('document.querySelector("input[name=usuario]").value="admin";document.querySelector("input[name=pass]").value="123";document.querySelector("input[name=pass]").closest("form").requestSubmit();true');
        await until('document.readyState === "complete" && location.pathname === "/"');
        await go('/Calidad/Panel');
        check(await evaluate('document.querySelectorAll(".cal-module").length===21'), 'Dashboard muestra 21 procesos autorizados');
        check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'), 'Dashboard sin desbordamiento horizontal');
        await capture('dashboard-escritorio');
        await go('/Calidad/Integracion');
        check(await evaluate('document.querySelectorAll(".cal-control-number").length>=7'), 'Control integrado muestra métricas de fuentes reales');
        check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'), 'Control integrado sin desbordamiento horizontal');
        await capture('control-integrado-escritorio');
        await go('/Calidad/Documentacion');
        check(await evaluate('document.querySelectorAll(".cal-manual-topic").length===30'), 'Manual presenta 30 temas');
        await evaluate('document.querySelector(\'.cal-manual-index a[href="#continuidad"]\').click();true');
        await until('document.getElementById("continuidad").open');
        check(await evaluate('document.getElementById("continuidad").innerText.includes("RTO")'), 'Índice abre el tema y sus campos');
        await capture('manual-continuidad-escritorio');
        await go('/Calidad/Documentacion?buscar=eficacia');
        check(await evaluate('document.querySelectorAll(".cal-manual-topic").length>0 && document.querySelectorAll(".cal-manual-topic").length<30'), 'Búsqueda reduce los temas');
        await go('/Calidad/Cambios/Registrar');
        check(await evaluate('document.body.innerText.includes("Plan de reversión") && document.querySelector("#cal_impacto")!==null'), 'Formulario de cambios incluye impacto, pruebas y reversión');
        await capture('gestion-cambios-formulario');
        await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
        for (const [route, name] of [['/Calidad/Integracion', 'control-integrado-movil'], ['/Calidad/Documentacion', 'manual-movil'], ['/Calidad/Agenda', 'agenda-movil']]) {
            await go(route);
            check(await evaluate('document.documentElement.scrollWidth<=innerWidth+1'), 'Sin desbordamiento móvil: ' + route);
            await capture(name);
        }
        await evaluate('document.documentElement.setAttribute("data-bs-theme","dark");true');
        await go('/Calidad/Documentacion#hallazgos');
        await until('document.getElementById("hallazgos").open');
        await evaluate('document.documentElement.setAttribute("data-bs-theme","dark");true');
        await capture('manual-hallazgos-oscuro');
        check(errors.length === 0, 'Sin errores JavaScript');
        console.log('RESULTADO: revisión visual de Calidad aprobada.');
    } finally {
        if (send) {
            const jar = await send('Network.getCookies', { urls: [session.baseUrl] }).catch(() => ({ cookies: [] }));
            await fetch(session.baseUrl + session.fin, { method: 'POST', headers: { Cookie: jar.cookies.map(c => c.name + '=' + c.value).join('; ') } }).catch(() => {});
            await send('Browser.close').catch(() => {});
        }
        ws?.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
