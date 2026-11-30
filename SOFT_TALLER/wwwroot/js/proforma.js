const ajustarProforma=()=>{
    const escala=Math.min(1,Math.max(0.15,(document.documentElement.clientWidth-48)/(210*96/25.4)));
    for(const hoja of document.querySelectorAll('.hoja-proforma'))hoja.style.zoom=String(escala);
};
let proformaPaginada=false;
const paginarProforma=()=>{
    if(proformaPaginada)return;
    const originales=[...document.querySelectorAll('.hoja-proforma')];
    if(!originales.length)return;
    const notas=[...originales[0].querySelectorAll('.observaciones-documento p')].map(p=>p.textContent.trim());
    for(const hoja of originales){hoja.style.zoom='1';hoja.querySelector('.observaciones-documento').replaceChildren();}
    const cabe=hoja=>{const contenido=hoja.querySelector('.contenido-proforma');return contenido.scrollHeight<=contenido.clientHeight+1;};
    // Encuentra el texto que cabe manteniendo los 13 puntos; nunca oculta el sobrante.
    const textoQueCabe=(hoja,elemento,texto)=>{
        let minimo=0,maximo=texto.length;
        while(minimo<maximo){const medio=Math.ceil((minimo+maximo)/2);elemento.textContent=texto.slice(0,medio);if(cabe(hoja))minimo=medio;else maximo=medio-1;}
        let corte=minimo;
        if(corte<texto.length){const espacio=texto.lastIndexOf(' ',corte);if(espacio>corte/2)corte=espacio+1;}
        elemento.textContent=texto.slice(0,corte).trimEnd();
        return texto.slice(corte).trimStart();
    };
    for(const original of originales){
        let hoja=original,descripcion=hoja.querySelector('td small'),pendiente=descripcion?.textContent.trim()??'';
        while(descripcion&&pendiente){
            descripcion.textContent=pendiente;
            if(cabe(hoja))break;
            const resto=textoQueCabe(hoja,descripcion,pendiente);
            if(resto===pendiente)throw new Error('Los datos de cabecera exceden el espacio de media hoja A4.');
            const siguiente=original.cloneNode(true);siguiente.style.zoom='1';
            siguiente.dataset.continuacion='true';
            siguiente.querySelector('td:nth-child(2) strong').textContent=original.querySelector('td:nth-child(2) strong').textContent+' (cont.)';
            for(const celda of siguiente.querySelectorAll('td:nth-child(n+3)'))celda.textContent='';
            hoja.after(siguiente);hoja=siguiente;descripcion=hoja.querySelector('td small');pendiente=resto;
        }
    }
    // Aprovecha el espacio para dos servicios breves, sin reducir su tamaño.
    let anterior=null;
    for(const hoja of [...document.querySelectorAll('.hoja-proforma')]){
        const fila=hoja.querySelector('tbody tr');
        if(anterior&&!hoja.dataset.continuacion&&!anterior.dataset.continuacion&&anterior.querySelectorAll('tbody tr').length<2){
            const copia=fila.cloneNode(true);anterior.querySelector('tbody').append(copia);
            if(cabe(anterior)){hoja.remove();continue;}
            copia.remove();
        }
        anterior=hoja;
    }
    let ultima=document.querySelector('main .hoja-proforma:last-child');
    const crearContinuacion=()=>{
        const siguiente=originales[0].cloneNode(true);siguiente.style.zoom='1';
        siguiente.querySelector('.detalle-documento').remove();siguiente.querySelector('.observaciones-documento').replaceChildren();
        ultima.after(siguiente);ultima=siguiente;
    };
    for(const nota of notas){
        let pendiente=nota;
        while(pendiente){
            const parrafo=document.createElement('p');parrafo.textContent=pendiente;ultima.querySelector('.observaciones-documento').append(parrafo);
            if(cabe(ultima))break;
            const resto=textoQueCabe(ultima,parrafo,pendiente);
            if(resto===pendiente)parrafo.remove();
            if(!ultima.querySelector('.detalle-documento')&&resto===pendiente)throw new Error('La cabecera no deja espacio para las observaciones.');
            crearContinuacion();pendiente=resto;
        }
    }
    const hojas=[...document.querySelectorAll('.hoja-proforma')];
    hojas.forEach((hoja,i)=>hoja.querySelector('.numero-pagina').textContent=`Página ${i+1} de ${hojas.length}`);
    proformaPaginada=true;ajustarProforma();
};
document.fonts.ready.then(paginarProforma);
document.getElementById('imprimir-proforma')?.addEventListener('click',()=>{paginarProforma();window.print();});
window.addEventListener('beforeprint',paginarProforma);
window.addEventListener('resize',ajustarProforma);
