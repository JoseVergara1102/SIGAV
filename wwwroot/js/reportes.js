document.querySelectorAll('[data-print]').forEach(button => {
    button.addEventListener('click', async event => {
        const control = event.currentTarget;
        if (control.disabled) return;
        const originalText = control.textContent;
        const url = new URL(location.href);
        url.searchParams.set('pdf', '1');
        url.searchParams.set('descargar', '1');
        let message = document.querySelector('[data-pdf-message]');
        if (!message) {
            message = document.createElement('p');
            message.dataset.pdfMessage = '';
            message.setAttribute('role', 'alert');
            document.querySelector('.report-tools')?.after(message);
        }
        message.textContent = '';
        control.textContent = 'Generando PDF…';
        control.disabled = true;
        try {
            const response = await fetch(url, { credentials: 'same-origin' });
            if (!response.ok || !response.headers.get('Content-Type')?.toLowerCase().includes('application/pdf')) {
                const isText = response.headers.get('Content-Type')?.toLowerCase().startsWith('text/plain');
                throw new Error(isText ? (await response.text()).slice(0, 500) : 'No se pudo descargar el PDF. Comprueba tu sesión y tus permisos e inténtalo de nuevo.');
            }
            const blob = await response.blob();
            if (await blob.slice(0, 5).text() !== '%PDF-') throw new Error('El servidor no devolvió un PDF válido. Inténtalo de nuevo.');
            const disposition = response.headers.get('Content-Disposition') || '';
            const filename = /filename="([^"]+)"/i.exec(disposition)?.[1]
                || /filename=([^;\s]+)/i.exec(disposition)?.[1] || 'documento-institucional.pdf';
            const objectUrl = URL.createObjectURL(blob);
            const link = document.createElement('a');
            link.href = objectUrl;
            link.download = filename;
            document.body.append(link);
            link.click();
            link.remove();
            setTimeout(() => URL.revokeObjectURL(objectUrl), 60000);
            message.textContent = 'PDF generado. Revisa las descargas de tu navegador.';
        } catch (error) {
            message.textContent = error.message || 'No se pudo descargar el PDF. Inténtalo de nuevo.';
        } finally {
            control.textContent = originalText;
            control.disabled = false;
        }
    });
});
