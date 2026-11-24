(() => {
    const fuente = document.getElementById('datos-indicadores');
    if (!fuente || typeof Chart === 'undefined') return;
    const datos = JSON.parse(fuente.textContent);
    let graficos = [];
    const dibujar = () => {
        graficos.forEach(grafico => grafico.destroy());
        const estilos = getComputedStyle(document.documentElement);
        const color = estilos.getPropertyValue('--texto').trim();
        const acento = estilos.getPropertyValue('--acento').trim();
        const suave = document.documentElement.dataset.tema === 'noche'
            ? '#727a87' : estilos.getPropertyValue('--acento-claro').trim();
        const borde = estilos.getPropertyValue('--borde').trim();
        const opciones = (leyenda, enteros = false) => ({
            responsive: true, maintainAspectRatio: false, animation: false,
            plugins: { legend: { display: leyenda, labels: { color } } },
            scales: {
                x: { ticks: { color }, grid: { display: false } },
                y: { beginAtZero: true, ticks: { color, ...(enteros ? { precision: 0 } : {}) }, grid: { color: borde } }
            }
        });
        graficos = [
            new Chart(document.getElementById('grafico-dinero'), {
                type: 'bar',
                data: { labels: datos.meses, datasets: [
                    { label: 'Ingresos cobrados (Bs)', data: datos.ingresos, backgroundColor: acento },
                    { label: 'Egresos pagados (Bs)', data: datos.egresos, backgroundColor: suave }
                ] },
                options: opciones(true)
            }),
            new Chart(document.getElementById('grafico-estados'), {
                type: 'bar',
                data: { labels: ['En espera', 'Activas', 'Terminadas'], datasets: [
                    { label: 'Órdenes', data: datos.estados, backgroundColor: acento }
                ] },
                options: opciones(false, true)
            })
        ];
    };
    dibujar();
    window.addEventListener('tema-cambiado', dibujar);
})();
