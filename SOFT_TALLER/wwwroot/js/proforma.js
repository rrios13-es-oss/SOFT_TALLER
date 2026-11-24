document.getElementById('imprimir-proforma')?.addEventListener('click',()=>window.print());
const ajustarProforma=()=>{
    const escala=Math.min(1,Math.max(0.15,(document.documentElement.clientWidth-48)/(420*96/25.4)));
    for(const hoja of document.querySelectorAll('.hoja-proforma'))hoja.style.zoom=String(escala);
};
ajustarProforma();
window.addEventListener('resize',ajustarProforma);
