// Solo se envía la consulta escrita; el navegador no recibe la clave de DeepSeek.
(() => {
    const formulario = document.getElementById('formulario-asistente');
    const consulta = document.getElementById('consulta-asistente');
    const boton = document.getElementById('enviar-consulta');
    const respuesta = document.getElementById('respuesta-asistente');
    const estado = document.getElementById('estado-asistente');
    consulta.addEventListener('input', () => { document.getElementById('contador-consulta').textContent = `${consulta.value.length} / 2000`; });
    fetch('/api/asistente/estado').then(async resultado => {
        if (!resultado.ok) throw new Error();
        const datos = await resultado.json();
        estado.textContent = datos.mensaje;
    }).catch(() => { estado.textContent = 'El asistente no está disponible en este momento.'; });
    formulario.addEventListener('submit', async evento => {
        evento.preventDefault();
        if (!consulta.value.trim() || boton.disabled) return;
        boton.disabled = true;
        respuesta.hidden = false;
        respuesta.textContent = 'Preparando tu respuesta…';
        const cancelador = new AbortController();
        const limite = setTimeout(() => cancelador.abort(), 55000);
        try {
            const resultado = await fetch('/api/asistente/conversar', {
                method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Verificacion': formulario.querySelector('input[name="__RequestVerificationToken"]').value },
                body: JSON.stringify({ consulta: consulta.value.trim() }), signal: cancelador.signal
            });
            const datos = await resultado.json();
            respuesta.textContent = resultado.ok ? datos.respuesta : datos.mensaje || 'No se pudo obtener una respuesta. Intenta de nuevo.';
        } catch (error) { respuesta.textContent = error.name === 'AbortError' ? 'El asistente tardó demasiado. Intenta de nuevo.' : 'No se pudo conectar con el asistente. Comprueba que el servicio esté iniciado.'; }
        finally { clearTimeout(limite); boton.disabled = false; }
    });
})();
