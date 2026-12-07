const fs = require('node:fs');
const session = JSON.parse(fs.readFileSync('artifacts/validacion-th-integral/sesion.json', 'utf8'));
(async () => {
    if (session.baseUrl !== 'http://127.0.0.1:5196' || !/^\/__pruebas\/fin\/[a-f0-9]{8}$/.test(session.fin)) throw new Error('Servidor de pruebas no reconocido');
    const cookies = new Map();
    function remember(response) { for (const c of response.headers.getSetCookie()) { const pair = c.split(';')[0]; const at = pair.indexOf('='); cookies.set(pair.slice(0, at), pair.slice(at + 1)); } }
    const cookie = () => [...cookies].map(([key, value]) => key + '=' + value).join('; ');
    const page = await fetch(session.baseUrl + '/Cuenta/Login'); remember(page);
    const html = await page.text();
    const token = /name="__RequestVerificationToken"[^>]*value="([^"]+)"/.exec(html)?.[1];
    if (!token) throw new Error('No se obtuvo token del servidor de pruebas');
    const login = await fetch(session.baseUrl + '/Cuenta/Login', { method: 'POST', redirect: 'manual', headers: { Cookie: cookie() }, body: new URLSearchParams({ usuario: session.portal, pass: '123', __RequestVerificationToken: token }) }); remember(login);
    if (login.status !== 302) throw new Error('No se autenticó la cuenta temporal de pruebas');
    const response = await fetch(session.baseUrl + session.fin, { method: 'POST', redirect: 'manual', headers: { Cookie: cookie() } });
    if (!response.ok) throw new Error('El servidor temporal no aceptó el cierre: ' + response.status);
    console.log('Servidor temporal detenido con autenticación; limpieza en curso.');
})().catch(error => { console.error(error); process.exitCode = 1; });
