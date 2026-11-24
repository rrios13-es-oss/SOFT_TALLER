using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;

namespace SOFT_TALLER.Servicios;

public class ServicioProformas(ContextoTaller db,GeneradorExcelProforma generador) {
    // El llamador debe envolver el cierre y esta captura en una sola transacción.
    public async Task GuardarCierreAsync(OrdenTrabajo orden,int actor,bool posterior=false) {
        if(orden.Estado!="Terminada")throw new ErrorOperacion("La proforma se emite al terminar la orden.");
        if(await db.Proformas.AnyAsync(p=>p.IdentificadorOrden==orden.Identificador))return;
        var cuenta=await db.Usuarios.AsNoTracking().Where(u=>u.Identificador==actor).Select(u=>new{u.IdentificadorTaller}).SingleAsync();
        var tallerId=orden.IdentificadorUsuarioRegistro.HasValue
            ?await db.Usuarios.Where(u=>u.Identificador==orden.IdentificadorUsuarioRegistro).Select(u=>u.IdentificadorTaller).SingleAsync()
            :cuenta.IdentificadorTaller;
        var taller=await db.Talleres.AsNoTracking().SingleAsync(t=>t.Identificador==tallerId);
        var cliente=await db.Clientes.AsNoTracking().SingleAsync(c=>c.Identificador==orden.IdentificadorCliente);
        var detalles=await db.DetallesOrdenes.AsNoTracking().Include(d=>d.Servicio).Where(d=>d.IdentificadorOrden==orden.Identificador&&!d.Anulado).OrderBy(d=>d.Identificador).ToListAsync();
        if(detalles.Count==0||detalles.Sum(d=>d.Subtotal)!=orden.Total)throw new ErrorOperacion("Revisa el total y los servicios antes de emitir la proforma.");
        var abonos=(await db.Cobros.AsNoTracking().Where(c=>c.IdentificadorOrden==orden.Identificador&&!c.Anulado).Select(c=>c.Importe).ToListAsync()).Sum();
        if(abonos>orden.Total)throw new ErrorOperacion("Los abonos superan el total de la orden.");
        static string Numero(decimal n)=>n.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
        var datos=new DatosProforma {
            Orden=orden.Identificador,FechaEmision=ServicioOperaciones.Ahora,FechaFinalizacion=orden.FechaFinalizacion??orden.Fecha,EmitidaPosteriormente=posterior,
            Taller=taller.Nombre,Nit=Numero(taller.DocumentoTributario),Direccion=taller.Direccion,TelefonoTaller=Numero(taller.Telefono),
            Cliente=$"{cliente.Nombre} {cliente.Apellido}".Trim(),DocumentoCliente=Numero(cliente.Documento),TelefonoCliente=Numero(cliente.Telefono),
            Remolque=orden.IdentificadorRemolque.HasValue?await db.Remolques.Where(r=>r.Identificador==orden.IdentificadorRemolque).Select(r=>r.Placa).SingleAsync():"Sin remolque",
            Semirremolque=orden.IdentificadorSemirremolque.HasValue?await db.Semirremolques.Where(s=>s.Identificador==orden.IdentificadorSemirremolque).Select(s=>s.Codigo).SingleAsync():"Sin semirremolque",
            Responsable=orden.IdentificadorTrabajador.HasValue?await db.Trabajadores.Where(t=>t.Identificador==orden.IdentificadorTrabajador).Select(t=>t.Nombre).SingleAsync():"Por asignar",
            Observaciones=orden.Observaciones,Total=orden.Total,Abonos=abonos,
            Servicios=detalles.Select(d=>new LineaProforma{Nombre=d.Servicio!.Nombre,Descripcion=d.Servicio.Descripcion,Cantidad=d.Cantidad,Precio=d.PrecioPactado,Subtotal=d.Subtotal}).ToList()
        };
        var logo=generador.Logo();var excel=generador.Generar(datos,logo);
        db.Proformas.Add(new ProformaOrden{IdentificadorOrden=orden.Identificador,IdentificadorUsuario=actor,FechaEmision=datos.FechaEmision,DatosJson=JsonSerializer.Serialize(datos),ArchivoExcel=excel,LogoPng=logo,HuellaExcel=Convert.ToHexString(SHA256.HashData(excel))});
        db.Bitacora.Add(new EntradaBitacora{IdentificadorUsuario=actor,Fecha=datos.FechaEmision,Hora=datos.FechaEmision,Accion="Proforma",Descripcion=$"Orden #{orden.Identificador}: proforma {datos.Numero} guardada con Excel y datos de emisión."});
    }

    public static DatosProforma Leer(ProformaOrden documento)=>JsonSerializer.Deserialize<DatosProforma>(documento.DatosJson)??throw new ErrorOperacion("No fue posible leer la proforma guardada.");
}
