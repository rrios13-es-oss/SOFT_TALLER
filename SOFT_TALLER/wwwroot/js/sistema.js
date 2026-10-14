// Navegación, menú adaptable y búsqueda de los módulos existentes.
(() => {
    const menu = document.getElementById('menu-lateral');
    const fondo = document.getElementById('fondo-menu');
    const abrir = document.querySelector('.abrir-menu');
    const cerrar = document.querySelector('.cerrar-menu');
    const cambiarMenu = (abierto) => {
        menu.classList.toggle('abierto', abierto);
        fondo.hidden = !abierto;
        abrir.setAttribute('aria-expanded', String(abierto));
        document.body.style.overflow = abierto ? 'hidden' : '';
        if (abierto) cerrar.focus(); else abrir.focus();
    };
    abrir.addEventListener('click', () => cambiarMenu(true));
    cerrar.addEventListener('click', () => cambiarMenu(false));
    fondo.addEventListener('click', () => cambiarMenu(false));
    const buscar = document.getElementById('buscar-modulo');
    const resultados = document.getElementById('resultados-busqueda');
    document.querySelectorAll('.cabecera-modulo').forEach(cabecera=>cabecera.addEventListener('click',()=>{
        const abierto=cabecera.getAttribute('aria-expanded')==='true';
        cabecera.setAttribute('aria-expanded',String(!abierto));
        document.getElementById(cabecera.getAttribute('aria-controls')).hidden=abierto;
    }));
    const enlaces = [...document.querySelectorAll('a.enlace-panel, a.enlace-submodulo')];
    const normalizar = (texto) => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
    buscar.addEventListener('input', () => {
        resultados.replaceChildren();
        const consulta = normalizar(buscar.value.trim());
        if (!consulta) { resultados.hidden = true; return; }
        const coincidencias = enlaces.filter(enlace => normalizar(enlace.textContent).includes(consulta));
        for (const coincidencia of coincidencias) {
            const enlace = document.createElement('a');
            enlace.href = coincidencia.getAttribute('href');
            enlace.textContent = coincidencia.textContent.trim();
            resultados.append(enlace);
        }
        if (!coincidencias.length) { const mensaje = document.createElement('p'); mensaje.textContent = 'No se encontró un módulo con ese nombre.'; resultados.append(mensaje); }
        resultados.hidden = false;
    });
    document.getElementById('buscador-menu').addEventListener('submit', evento => {
        evento.preventDefault();
        const primero = resultados.querySelector('a');
        if (!resultados.hidden && primero) primero.click();
    });
    document.addEventListener('click', evento => { if (!evento.target.closest('.buscador-menu')) resultados.hidden = true; });
    document.addEventListener('keydown', evento => {
        if (evento.key === 'Escape') { resultados.hidden = true; if (menu.classList.contains('abierto')) cambiarMenu(false); }
        if (evento.key === '/' && !['INPUT', 'TEXTAREA'].includes(document.activeElement.tagName)) { evento.preventDefault(); buscar.focus(); }
        if (evento.key === 'Tab' && menu.classList.contains('abierto')) {
            const controles = [...menu.querySelectorAll('a,button')].filter(control => control.offsetParent !== null);
            const primero = controles[0], ultimo = controles.at(-1);
            if (evento.shiftKey && document.activeElement === primero) { evento.preventDefault(); ultimo.focus(); }
            else if (!evento.shiftKey && document.activeElement === ultimo) { evento.preventDefault(); primero.focus(); }
        }
    });
    window.matchMedia('(min-width: 801px)').addEventListener('change', evento => { if(evento.matches && menu.classList.contains('abierto')) cambiarMenu(false); });
})();
