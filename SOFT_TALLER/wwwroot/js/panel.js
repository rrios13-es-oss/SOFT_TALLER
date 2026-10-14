// Chart.js utiliza los resultados consultados en SQL Server, sin cifras de ejemplo.
(() => {
    const origen = document.getElementById('datos-panel');
    if (!origen || typeof Chart === 'undefined') return;
    const datos = JSON.parse(origen.textContent);
    const estilo = getComputedStyle(document.documentElement);
    const color = nombre => estilo.getPropertyValue(nombre).trim();
    const paleta = [color('--acento'), color('--lateral'), color('--acento-claro'), color('--texto-claro'), color('--oscuro')];
    Chart.defaults.font.family = "'Segoe UI', system-ui, sans-serif";
    Chart.defaults.font.size = 10;
    Chart.defaults.color = color('--texto-secundario');
    const animar = !window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    new Chart(document.getElementById('grafico-compras'), {
        type: 'bar',
        data: { labels: datos.compras.map(mes => mes.Mes), datasets: [{ label: 'Compras registradas', data: datos.compras.map(mes => mes.Total), backgroundColor: color('--acento'), borderRadius: 5, maxBarThickness: 26 }] },
        options: { responsive: true, maintainAspectRatio: false, animation: animar, plugins: { legend: { display: false }, tooltip: { callbacks: { label: contexto => 'Bs ' + Number(contexto.raw).toLocaleString('es-BO', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) } } }, scales: { x: { grid: { display: false }, border: { display: false }, ticks: { maxRotation: 0 } }, y: { beginAtZero: true, suggestedMax: datos.compras.some(mes => mes.Total > 0) ? undefined : 100, border: { display: false }, grid: { color: color('--borde') }, ticks: { callback: valor => 'Bs ' + Number(valor).toLocaleString('es-BO'), maxTicksLimit: 4 } } } }
    });
    const hayOrdenes = datos.estados.length > 0;
    new Chart(document.getElementById('grafico-ordenes'), {
        type: 'doughnut',
        data: { labels: hayOrdenes ? datos.estados.map(estado => estado.Estado) : ['Sin órdenes'], datasets: [{ data: hayOrdenes ? datos.estados.map(estado => estado.Cantidad) : [1], backgroundColor: hayOrdenes ? paleta : [color('--borde')], borderWidth: hayOrdenes ? 3 : 0, borderColor: color('--blanco'), hoverOffset: hayOrdenes ? 3 : 0 }] },
        options: { responsive: true, maintainAspectRatio: false, cutout: '78%', animation: animar, plugins: { legend: { display: false }, tooltip: { enabled: hayOrdenes } } }
    });
    document.querySelectorAll('.leyenda-estados>div .punto-estado').forEach((punto, indice) => { punto.style.backgroundColor = paleta[indice % paleta.length]; });
})();
