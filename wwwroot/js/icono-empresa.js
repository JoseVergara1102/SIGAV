// Icono de la pestaña: recorta del logo de la empresa su símbolo, porque completo no se distingue a ese tamaño.
(() => {
    const enlace = document.querySelector('link[data-icono-empresa]'); if (!enlace) return;
    const clave = 'sigav.icono', origen = enlace.getAttribute('href');
    const poner = dato => { enlace.type = 'image/png'; enlace.href = dato; };
    try { const previo = JSON.parse(localStorage.getItem(clave) || 'null'); if (previo?.origen === origen && previo.dato?.startsWith('data:image/png')) { poner(previo.dato); return; } } catch { /* Sin almacenamiento se vuelve a preparar. */ }
    const imagen = new Image();
    imagen.onload = () => {
        try {
            const mayor = Math.max(imagen.naturalWidth, imagen.naturalHeight); if (!mayor) return;
            const escala = Math.min(1, 96 / mayor), ancho = Math.max(1, Math.round(imagen.naturalWidth * escala)), alto = Math.max(1, Math.round(imagen.naturalHeight * escala));
            const lienzo = document.createElement('canvas'); lienzo.width = ancho; lienzo.height = alto;
            const pincel = lienzo.getContext('2d', { willReadFrequently: true }); pincel.drawImage(imagen, 0, 0, ancho, alto);
            const puntos = pincel.getImageData(0, 0, ancho, alto).data;
            // Suma acumulada de los puntos con color; si el logo no tiene color, cuentan los que no son fondo.
            const sumar = cuenta => {
                const s = new Float64Array((ancho + 1) * (alto + 1));
                for (let y = 0; y < alto; y++) for (let x = 0; x < ancho; x++) {
                    const i = (y * ancho + x) * 4, a = puntos[i + 3], max = Math.max(puntos[i], puntos[i + 1], puntos[i + 2]), min = Math.min(puntos[i], puntos[i + 1], puntos[i + 2]);
                    s[(y + 1) * (ancho + 1) + x + 1] = (a > 128 && cuenta(max, min) ? 1 : 0) + s[y * (ancho + 1) + x + 1] + s[(y + 1) * (ancho + 1) + x] - s[y * (ancho + 1) + x];
                }
                return s;
            };
            let suma = sumar((max, min) => max - min > 40); if (suma[suma.length - 1] < ancho * alto * .02) suma = sumar((max, min) => min < 235);
            const total = suma[suma.length - 1]; if (!total) return;
            // El símbolo es el cuadrado que reúne más color en menos espacio.
            let mejor = { nota: -1 };
            for (let lado = Math.max(8, Math.round(Math.min(ancho, alto) * .2)); lado <= Math.min(ancho, alto); lado++)
                for (let y = 0; y + lado <= alto; y++) for (let x = 0; x + lado <= ancho; x++) {
                    const n = suma[(y + lado) * (ancho + 1) + x + lado] - suma[y * (ancho + 1) + x + lado] - suma[(y + lado) * (ancho + 1) + x] + suma[y * (ancho + 1) + x], nota = n * n / (lado * lado);
                    if (nota > mejor.nota) mejor = { nota, x, y, lado };
                }
            const margen = mejor.lado * .03, lado = (mejor.lado + margen * 2) / escala, icono = document.createElement('canvas'); icono.width = icono.height = 64;
            const trazo = icono.getContext('2d'); trazo.imageSmoothingQuality = 'high'; trazo.beginPath(); trazo.roundRect(0, 0, 64, 64, 10); trazo.clip(); trazo.fillStyle = '#fff'; trazo.fillRect(0, 0, 64, 64);
            trazo.drawImage(imagen, (mejor.x - margen) / escala, (mejor.y - margen) / escala, lado, lado, 0, 0, 64, 64);
            const dato = icono.toDataURL('image/png'); poner(dato);
            try { localStorage.setItem(clave, JSON.stringify({ origen, dato })); } catch { /* Solo evita prepararlo de nuevo. */ }
        } catch { /* Queda el logo completo. */ }
    };
    imagen.src = origen;
})();
