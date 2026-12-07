const fs = require('node:fs');
const path = require('node:path');
const output = path.resolve('artifacts/validacion-th-integral');
const session = JSON.parse(fs.readFileSync(path.join(output, 'sesion.json'), 'utf8'));
const cdp = process.argv[2] || 'http://127.0.0.1:9334';
const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
(async () => {
    let ws, send;
    try {
        const targets = await (await fetch(cdp + '/json/list')).json();
        const target = targets.find(t => t.type === 'page');
        if (!target) throw new Error('No se encontró la página de pruebas de Chrome.');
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
        const evaluate = async expression => {
            const result = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
            if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
            return result.result.value;
        };
        const check = (ok, message) => { if (!ok) throw new Error(message); console.log('OK: ' + message); };
        async function until(expression) {
            for (let n = 0; n < 120; n++) { if (await evaluate(expression)) return; await pause(100); }
            throw new Error('Tiempo agotado: ' + expression);
        }
        async function go(route) {
            await send('Page.navigate', { url: session.baseUrl + route });
            await until('document.readyState === "complete" && location.pathname === ' + JSON.stringify(new URL(route, session.baseUrl).pathname));
            await pause(200);
        }
        async function capture(name) {
            const metrics = await send('Page.getLayoutMetrics');
            const result = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width: metrics.cssLayoutViewport.clientWidth, height: Math.min(2400, metrics.cssContentSize.height), scale: 1 } });
            fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(result.data, 'base64'));
        }
        async function login(user, landing) {
            await send('Network.clearBrowserCookies'); await go('/Cuenta/Login');
            await evaluate('document.querySelector("input[name=usuario]").value=' + JSON.stringify(user) + ';document.querySelector("input[name=pass]").value="123";document.querySelector("input[name=pass]").closest("form").requestSubmit();true');
            await until('document.readyState === "complete" && location.pathname === ' + JSON.stringify(landing));
        }
        await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
        await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });
        await login(session.gestor, '/');
        await go('/TalentoHumano/Panel');
        check(await evaluate('document.body.innerText.includes("Una ficha conecta")'), 'Dashboard integra el acceso a las hojas de vida y procesos');
        check(await evaluate('document.documentElement.scrollWidth <= innerWidth + 1'), 'Dashboard sin desbordamiento horizontal');
        await capture('dashboard-escritorio');
        await go('/TalentoHumano/Ficha/Index/' + session.ficha);
        check(await evaluate('document.body.innerText.includes("Trayectoria institucional") && document.body.innerText.includes("Requisitos y vigencias")'), 'Ficha conecta trayectoria, expediente y requisitos');
        await capture('ficha-integral-escritorio');
        await go('/TalentoHumano/Habilitacion?q=' + encodeURIComponent(session.documento));
        check(await evaluate('document.body.innerText.includes("Por vencer")'), 'Matriz presenta el estado de vigencia calculado');
        await capture('matriz-cumplimiento');
        await go('/Guia?grupo=TalentoHumano&q=habilitacion');
        check(await evaluate('document.body.innerText.includes("Ruta de trabajo")'), 'Guía filtrada muestra instrucciones de las herramientas');
        await capture('guia-institucional');
        await login(session.portal, '/TalentoHumano/Portal');
        check(await evaluate('document.querySelectorAll(".ti-portal-services a").length >= 9'), 'Portal ofrece servicios de autoservicio');
        check(await evaluate('!document.body.innerText.includes("CONTACTO_PRIVADO_")'), 'Portal no expone el contacto de otra ficha');
        await capture('portal-escritorio');
        await evaluate(`document.querySelector('[data-portal-tab="#portalTurnos"]').click();true`);
        check(await evaluate('document.querySelector("#portalTurnos").classList.contains("active")'), 'Acceso rápido activa la pestaña de turnos');
        await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
        await go('/TalentoHumano/Portal');
        check(await evaluate('document.documentElement.scrollWidth <= innerWidth + 1'), 'Portal usable en móvil sin desbordamiento horizontal');
        await capture('portal-movil');
        check(errors.length === 0, 'Sin errores JavaScript en los recorridos');
        console.log('RESULTADO: revisión de navegador de Talento Humano aprobada.');
    } finally {
        if (send) {
            const jar = await send('Network.getCookies', { urls: [session.baseUrl] }).catch(() => ({ cookies: [] }));
            await fetch(session.baseUrl + session.fin, { method: 'POST', headers: { Cookie: jar.cookies.map(c => c.name + '=' + c.value).join('; ') } }).catch(() => {});
        }
        if (send) await send('Browser.close').catch(() => {});
        ws?.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
