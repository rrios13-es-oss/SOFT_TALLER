using System.Data;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
namespace SOFT_TALLER.Servicios;

public class ServicioOperaciones(ContextoTaller db,ServicioProformas proformas) {
    public static DateTime Ahora=>DateTime.UtcNow.AddHours(-4);
    public async Task<bool> PuedeAsync(int actor,string funcion,string accion="Consultar") {
        var cuenta=await db.Usuarios.AsNoTracking().Where(u=>u.Identificador==actor).Select(u=>new{u.Estado,u.IdentificadorRol,NombreRol=u.Rol!.Nombre}).SingleOrDefaultAsync();
        if(cuenta is null||cuenta.Estado!="Activo")return false;
        if(cuenta.NombreRol.Trim().Equals("Administrador",StringComparison.OrdinalIgnoreCase))return true;
        return await db.Permisos.AnyAsync(p=>p.IdentificadorRol==cuenta.IdentificadorRol&&p.Funcion!.Nombre==funcion&&p.Mostrar&&(accion=="Consultar"||accion=="Registrar"&&p.Guardar||accion=="Editar"&&p.Modificar||accion=="Anular"&&p.Eliminar));
    }
    public async Task ExigirAsync(int actor,string funcion,string accion="Consultar") {
        if(!await PuedeAsync(actor,funcion,accion))throw new UnauthorizedAccessException();
    }
    private async Task<T> Transaccion<T>(Func<Task<T>> trabajo) {
        db.ChangeTracker.Clear();
        await using var transaccion=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try {var resultado=await trabajo();await db.SaveChangesAsync();await transaccion.CommitAsync();return resultado;}
        catch {await transaccion.RollbackAsync();db.ChangeTracker.Clear();throw;}
    }
    private void Auditar(int actor,string accion,string descripcion)=>db.Bitacora.Add(new EntradaBitacora{IdentificadorUsuario=actor,Accion=accion,Descripcion=descripcion.Length>250?descripcion[..250]:descripcion,Fecha=Ahora,Hora=Ahora});
    private static void Codigo(Guid codigo){if(codigo==Guid.Empty)throw new ErrorOperacion("Actualiza el formulario antes de guardar.");}
    private static decimal Positivo(decimal numero,int escala=2,decimal limite=99999999.99m){if(numero<=0||numero>limite||decimal.Round(numero,escala)!=numero)throw new ErrorOperacion("Revisa la cantidad o importe y sus decimales.");return numero;}
    private static string Texto(string? texto,int longitud,bool obligatorio=true){var valor=(texto??"").Trim();if(valor.Length>longitud||obligatorio&&valor.Length==0)throw new ErrorOperacion($"Completa el texto; admite hasta {longitud} caracteres.");return valor;}
    private async Task<OrdenTrabajo> OrdenActiva(int id){var orden=await db.Ordenes.SingleOrDefaultAsync(o=>o.Identificador==id)??throw new ErrorOperacion("La orden no existe.");if(orden.Estado!="Activa")throw new ErrorOperacion("Esta operación requiere una orden activa.");return orden;}
    public async Task<int> CrearOrdenAsync(SolicitudOrden datos,int actor) {
        await ExigirAsync(actor,"OrdenDeTrab","Registrar");Codigo(datos.CodigoOperacion);
        return await Transaccion(async()=>{
            var anterior=await db.Ordenes.SingleOrDefaultAsync(o=>o.CodigoOperacion==datos.CodigoOperacion);if(anterior is not null)return anterior.Identificador;
            if(!await db.Clientes.AnyAsync(c=>c.Identificador==datos.Cliente))throw new ErrorOperacion("Selecciona un cliente registrado.");
            if(datos.Remolque.HasValue&&!await db.Remolques.AnyAsync(r=>r.Identificador==datos.Remolque&&r.IdentificadorCliente==datos.Cliente))throw new ErrorOperacion("El remolque no pertenece al cliente seleccionado.");
            if(datos.Semirremolque.HasValue&&(!datos.Remolque.HasValue||!await db.Semirremolques.AnyAsync(s=>s.Identificador==datos.Semirremolque&&s.IdentificadorRemolque==datos.Remolque)))throw new ErrorOperacion("El semirremolque no corresponde al remolque elegido.");
            if(datos.Trabajador.HasValue&&!await db.Trabajadores.AnyAsync(t=>t.Identificador==datos.Trabajador))throw new ErrorOperacion("Selecciona un trabajador registrado.");
            var orden=new OrdenTrabajo{Estado="En espera",Fecha=Ahora,IdentificadorCliente=datos.Cliente,IdentificadorRemolque=datos.Remolque,IdentificadorSemirremolque=datos.Semirremolque,IdentificadorTrabajador=datos.Trabajador,IdentificadorUsuarioRegistro=actor,Observaciones=Texto(datos.Observaciones,1000,false),CodigoOperacion=datos.CodigoOperacion};
            db.Ordenes.Add(orden);await db.SaveChangesAsync();Auditar(actor,"Registrar",$"Orden #{orden.Identificador}: creada en espera.");return orden.Identificador;
        });
    }
    public async Task EstadoOrdenAsync(int id,string estado,int actor) {
        await ExigirAsync(actor,"OrdenDeTrab","Editar");
        await Transaccion(async()=>{var orden=await db.Ordenes.SingleOrDefaultAsync(o=>o.Identificador==id)??throw new ErrorOperacion("La orden no existe.");
            if(orden.Estado==estado)return true;
            if(!(orden.Estado=="En espera"&&estado=="Activa"||orden.Estado=="Activa"&&estado=="Terminada"))throw new ErrorOperacion("El cambio de estado no está permitido.");
            if(estado=="Terminada"&&!await db.DetallesOrdenes.AnyAsync(d=>d.IdentificadorOrden==id&&!d.Anulado))throw new ErrorOperacion("Agrega al menos un servicio antes de terminar la orden.");
            orden.Estado=estado;if(estado=="Terminada"){orden.FechaFinalizacion=Ahora;await db.SaveChangesAsync();await proformas.GuardarCierreAsync(orden,actor);}Auditar(actor,"Estado",$"Orden #{id}: {estado}.");return true;
        });
    }
    public async Task AgregarServicioAsync(int ordenId,int servicioId,decimal cantidad,decimal? precio,Guid codigo,int actor) {
        await ExigirAsync(actor,"OrdenDeTrab","Editar");Codigo(codigo);Positivo(cantidad,0,999999m);
        await Transaccion(async()=>{
            if(await db.DetallesOrdenes.AnyAsync(d=>d.CodigoOperacion==codigo&&d.IdentificadorOrden==ordenId))return true;
            var orden=await OrdenActiva(ordenId);var servicio=await db.Servicios.Include(s=>s.Categoria).SingleOrDefaultAsync(s=>s.Identificador==servicioId)??throw new ErrorOperacion("Selecciona un servicio.");
            if(servicio.Categoria!.Estado.StartsWith("Inactiv",StringComparison.OrdinalIgnoreCase))throw new ErrorOperacion("La categoría de ese servicio está inactiva.");
            var pactado=Positivo(precio??servicio.Costo);var subtotal=decimal.Round(cantidad*pactado,2);Positivo(orden.Total+subtotal);
            db.DetallesOrdenes.Add(new DetalleOrden{IdentificadorOrden=ordenId,IdentificadorServicio=servicioId,Cantidad=cantidad,PrecioPactado=pactado,Subtotal=subtotal,CodigoOperacion=codigo});orden.Total+=subtotal;Auditar(actor,"Servicio",$"Orden #{ordenId}: servicio #{servicioId}, cantidad {cantidad}, subtotal Bs {subtotal:0.00}.");return true;
        });
    }
    public async Task AnularServicioAsync(int ordenId,int detalleId,string motivo,int actor) {
        await ExigirAsync(actor,"OrdenDeTrab","Anular");motivo=Texto(motivo,200);
        await Transaccion(async()=>{var orden=await OrdenActiva(ordenId);var detalle=await db.DetallesOrdenes.SingleOrDefaultAsync(d=>d.Identificador==detalleId&&d.IdentificadorOrden==ordenId)??throw new ErrorOperacion("El detalle no existe.");if(detalle.Anulado)return true;
            var cobrado=(await db.Cobros.Where(c=>c.IdentificadorOrden==ordenId&&!c.Anulado).Select(c=>c.Importe).ToListAsync()).Sum();
            if(orden.Total-detalle.Subtotal<cobrado)throw new ErrorOperacion("El total no puede quedar por debajo de lo cobrado. Revisa primero los abonos.");
            detalle.Anulado=true;orden.Total-=detalle.Subtotal;Auditar(actor,"Anular",$"Orden #{ordenId}: servicio #{detalleId} anulado. {motivo}");return true;});
    }
    private async Task MoverStock(int stockId,decimal diferencia,string tipo,int actor,Guid codigo,int? orden=null,int? detalleCompra=null,string motivo="",int? reversion=null,decimal? costo=null) {
        var stock=await db.Existencias.AsNoTracking().SingleOrDefaultAsync(e=>e.Identificador==stockId)??throw new ErrorOperacion("No existe la combinación de insumo y almacén.");
        var modificadas=await db.Existencias.Where(e=>e.Identificador==stockId&&e.CantidadActual+diferencia>=0&&e.CantidadActual+diferencia<1000000000000000000m).ExecuteUpdateAsync(c=>c.SetProperty(e=>e.CantidadActual,e=>e.CantidadActual+diferencia).SetProperty(e=>e.FechaActualizacion,Ahora));
        if(modificadas!=1)throw new ErrorOperacion("No hay existencias suficientes para realizar esta operación.");
        db.Movimientos.Add(new MovimientoInsumo{IdentificadorExistencia=stockId,Cantidad=diferencia,PrecioCosto=costo??stock.Precio,Tipo=tipo,Fecha=Ahora,IdentificadorUsuario=actor,CodigoOperacion=codigo,IdentificadorOrden=orden,IdentificadorDetalleCompra=detalleCompra,Motivo=motivo,IdentificadorReversion=reversion});
    }
    public async Task ConsumirAsync(int ordenId,int stockId,decimal cantidad,Guid codigo,int actor) {
        await ExigirAsync(actor,"OrdenDeTrab","Editar");await ExigirAsync(actor,"MovimientoInsumo","Registrar");Positivo(cantidad,2,999999999m);Codigo(codigo);
        await Transaccion(async()=>{if(await db.Movimientos.AnyAsync(m=>m.CodigoOperacion==codigo&&m.IdentificadorOrden==ordenId))return true;await OrdenActiva(ordenId);await MoverStock(stockId,-cantidad,"Consumo",actor,codigo,orden:ordenId);Auditar(actor,"Consumir",$"Orden #{ordenId}: consumo de {cantidad} del stock #{stockId}.");return true;});
    }
    public async Task RevertirConsumoAsync(int ordenId,int movimientoId,string motivo,int actor) {
        await ExigirAsync(actor,"MovimientoInsumo","Anular");await ExigirAsync(actor,"OrdenDeTrab","Editar");motivo=Texto(motivo,200);
        await Transaccion(async()=>{await OrdenActiva(ordenId);var m=await db.Movimientos.AsNoTracking().SingleOrDefaultAsync(m=>m.Identificador==movimientoId&&m.IdentificadorOrden==ordenId&&m.Tipo=="Consumo")??throw new ErrorOperacion("El consumo no existe.");if(await db.Movimientos.AnyAsync(r=>r.IdentificadorReversion==m.Identificador))return true;
            await MoverStock(m.IdentificadorExistencia,-m.Cantidad,"Devolución",actor,Guid.NewGuid(),orden:ordenId,motivo:motivo,reversion:m.Identificador);Auditar(actor,"Devolver",$"Orden #{ordenId}: consumo #{movimientoId} revertido. {motivo}");return true;});
    }
    public async Task ExistenciaAsync(int insumo,int almacen,decimal cantidad,decimal minimo,string motivo,Guid codigo,int actor) {
        await ExigirAsync(actor,"MovimientoInsumo","Editar");Codigo(codigo);if(cantidad<0||minimo<0||cantidad>999999999||minimo>99999999||decimal.Round(cantidad,2)!=cantidad||decimal.Round(minimo,2)!=minimo)throw new ErrorOperacion("Revisa la cantidad y el mínimo de existencias.");motivo=Texto(motivo,200);
        await Transaccion(async()=>{if(await db.Movimientos.AnyAsync(m=>m.CodigoOperacion==codigo))return true;var material=await db.Insumos.FindAsync(insumo)??throw new ErrorOperacion("El insumo no existe.");if(!await db.Almacenes.AnyAsync(a=>a.Identificador==almacen))throw new ErrorOperacion("Selecciona un almacén.");
            var stock=await db.Existencias.SingleOrDefaultAsync(e=>e.IdentificadorInsumo==insumo&&e.IdentificadorAlmacen==almacen);
            if(stock is null){stock=new Existencia{IdentificadorInsumo=insumo,IdentificadorAlmacen=almacen,Precio=material.PrecioUnitario,FechaActualizacion=Ahora};db.Existencias.Add(stock);await db.SaveChangesAsync();}
            var diferencia=cantidad-stock.CantidadActual;stock.CantidadMinima=minimo;await db.SaveChangesAsync();
            await MoverStock(stock.Identificador,diferencia,"Ajuste",actor,codigo,motivo:motivo);Auditar(actor,"Existencia",$"Insumo #{insumo}, almacén #{almacen}: existencia {cantidad}, mínimo {minimo}. {motivo}");return true;});
    }
    public async Task CobrarAsync(int ordenId,decimal importe,string medio,string referencia,Guid codigo,int actor) {
        await ExigirAsync(actor,"CobroOrden","Registrar");Positivo(importe);Codigo(codigo);referencia=Texto(referencia,100,false);if(!new[]{"Efectivo","Transferencia","QR","Tarjeta"}.Contains(medio))throw new ErrorOperacion("Selecciona un medio de pago válido.");
        await Transaccion(async()=>{if(await db.Cobros.AnyAsync(c=>c.CodigoOperacion==codigo&&c.IdentificadorOrden==ordenId))return true;var orden=await db.Ordenes.SingleOrDefaultAsync(o=>o.Identificador==ordenId)??throw new ErrorOperacion("La orden no existe.");
            var cobrado=(await db.Cobros.Where(c=>c.IdentificadorOrden==ordenId&&!c.Anulado).Select(c=>c.Importe).ToListAsync()).Sum();if(cobrado+importe>orden.Total)throw new ErrorOperacion("El abono supera el saldo pendiente de la orden.");
            db.Cobros.Add(new CobroOrden{IdentificadorOrden=ordenId,Importe=importe,Medio=medio,Referencia=referencia,Fecha=Ahora,IdentificadorUsuario=actor,CodigoOperacion=codigo});Auditar(actor,"Cobrar",$"Orden #{ordenId}: abono Bs {importe:0.00} por {medio}.");return true;});
    }
    public async Task AnularCobroAsync(int ordenId,int cobroId,string motivo,int actor) {
        await ExigirAsync(actor,"CobroOrden","Anular");motivo=Texto(motivo,200);await Transaccion(async()=>{var cobro=await db.Cobros.SingleOrDefaultAsync(c=>c.Identificador==cobroId&&c.IdentificadorOrden==ordenId)??throw new ErrorOperacion("El cobro no existe.");if(!cobro.Anulado){cobro.Anulado=true;cobro.MotivoAnulacion=motivo;Auditar(actor,"Anular cobro",$"Orden #{ordenId}: cobro #{cobroId} anulado. {motivo}");}return true;});
    }
    public async Task<int> CrearCompraAsync(string tipo,string descripcion,DateTime fecha,decimal comprobante,Guid codigo,int actor) {
        await ExigirAsync(actor,"Compra","Registrar");Codigo(codigo);descripcion=Texto(descripcion,250);if(!new[]{"Compra","Gasto"}.Contains(tipo)||fecha.Year<1753||comprobante<0||comprobante>=10000000000m||decimal.Round(comprobante)!=comprobante)throw new ErrorOperacion("Revisa el tipo, fecha y comprobante.");
        return await Transaccion(async()=>{var anterior=await db.Compras.SingleOrDefaultAsync(c=>c.CodigoOperacion==codigo);if(anterior is not null)return anterior.Identificador;var compra=new Compra{Tipo=tipo,Descripcion=descripcion,Fecha=fecha,Estado="Borrador",IdentificadorUsuarioRegistro=actor,NumeroIngreso=comprobante,CodigoOperacion=codigo};db.Compras.Add(compra);await db.SaveChangesAsync();Auditar(actor,"Registrar",$"Compra #{compra.Identificador}: {tipo} en borrador.");return compra.Identificador;});
    }
    public async Task DetalleCompraAsync(int compraId,int? insumo,int? almacen,string concepto,decimal cantidad,decimal precio,Guid codigo,int actor) {
        await ExigirAsync(actor,"Compra","Editar");Positivo(cantidad);Positivo(precio);Codigo(codigo);
        await Transaccion(async()=>{if(await db.DetallesCompras.AnyAsync(d=>d.CodigoOperacion==codigo&&d.IdentificadorCompra==compraId))return true;var compra=await db.Compras.SingleOrDefaultAsync(c=>c.Identificador==compraId)??throw new ErrorOperacion("La compra no existe.");if(compra.Estado!="Borrador")throw new ErrorOperacion("Solo puedes agregar detalles a una compra en borrador.");
            if(compra.Tipo=="Compra"){var material=await db.Insumos.FindAsync(insumo??0)??throw new ErrorOperacion("Selecciona un insumo.");if(!await db.Almacenes.AnyAsync(a=>a.Identificador==almacen))throw new ErrorOperacion("Selecciona el almacén de destino.");concepto=material.Nombre;}else{concepto=Texto(concepto,250);insumo=null;almacen=null;}
            var subtotal=decimal.Round(cantidad*precio,2);Positivo(compra.Total+subtotal);db.DetallesCompras.Add(new DetalleCompra{IdentificadorCompra=compraId,IdentificadorInsumo=insumo,IdentificadorAlmacen=almacen,Concepto=concepto,Cantidad=cantidad,PrecioUnitario=precio,Subtotal=subtotal,CodigoOperacion=codigo});compra.Total+=subtotal;Auditar(actor,"Detalle compra",$"Compra #{compraId}: detalle {concepto}, subtotal Bs {subtotal:0.00}.");return true;});
    }
    public async Task AnularDetalleCompraAsync(int compraId,int detalleId,string motivo,int actor) {
        await ExigirAsync(actor,"Compra","Editar");motivo=Texto(motivo,200);await Transaccion(async()=>{var compra=await db.Compras.SingleOrDefaultAsync(c=>c.Identificador==compraId)??throw new ErrorOperacion("La compra no existe.");if(compra.Estado!="Borrador")throw new ErrorOperacion("La compra ya está confirmada.");var detalle=await db.DetallesCompras.SingleOrDefaultAsync(d=>d.Identificador==detalleId&&d.IdentificadorCompra==compraId)??throw new ErrorOperacion("El detalle no existe.");if(!detalle.Anulado){detalle.Anulado=true;compra.Total-=detalle.Subtotal;Auditar(actor,"Anular detalle",$"Compra #{compraId}: detalle #{detalleId} anulado. {motivo}");}return true;});
    }
    public async Task ConfirmarCompraAsync(int compraId,int actor) {
        await ExigirAsync(actor,"Compra","Editar");await Transaccion(async()=>{var compra=await db.Compras.SingleOrDefaultAsync(c=>c.Identificador==compraId)??throw new ErrorOperacion("La compra no existe.");if(compra.Estado=="Confirmada")return true;if(compra.Estado!="Borrador")throw new ErrorOperacion("La compra no está en borrador.");
            var detalles=await db.DetallesCompras.AsNoTracking().Where(d=>d.IdentificadorCompra==compraId&&!d.Anulado).ToListAsync();if(detalles.Count==0)throw new ErrorOperacion("Agrega al menos un detalle.");compra.Total=Positivo(detalles.Sum(d=>d.Subtotal));
            if(compra.Tipo=="Compra")foreach(var detalle in detalles){if(detalle.IdentificadorInsumo is null||detalle.IdentificadorAlmacen is null)throw new ErrorOperacion("Cada insumo necesita su almacén de destino.");var stock=await db.Existencias.AsNoTracking().SingleOrDefaultAsync(e=>e.IdentificadorInsumo==detalle.IdentificadorInsumo&&e.IdentificadorAlmacen==detalle.IdentificadorAlmacen);if(stock is null){stock=new Existencia{IdentificadorInsumo=detalle.IdentificadorInsumo.Value,IdentificadorAlmacen=detalle.IdentificadorAlmacen.Value,Precio=detalle.PrecioUnitario,FechaActualizacion=Ahora};db.Existencias.Add(stock);await db.SaveChangesAsync();}await MoverStock(stock.Identificador,detalle.Cantidad,"Compra",actor,Guid.NewGuid(),detalleCompra:detalle.Identificador,costo:detalle.PrecioUnitario);}
            compra.Estado="Confirmada";compra.FechaPago=Ahora;Auditar(actor,"Confirmar compra",$"Compra #{compraId}: egreso pagado Bs {compra.Total:0.00}.");return true;});
    }
    public async Task AnularCompraAsync(int compraId,string motivo,int actor) {
        await ExigirAsync(actor,"Compra","Anular");motivo=Texto(motivo,200);await Transaccion(async()=>{var compra=await db.Compras.SingleOrDefaultAsync(c=>c.Identificador==compraId)??throw new ErrorOperacion("La compra no existe.");if(compra.Estado=="Anulada")return true;
            if(compra.Estado=="Confirmada"){var movimientos=await db.Movimientos.AsNoTracking().Where(m=>m.DetalleCompra!.IdentificadorCompra==compraId&&m.Tipo=="Compra").ToListAsync();foreach(var movimiento in movimientos)await MoverStock(movimiento.IdentificadorExistencia,-movimiento.Cantidad,"Anulación compra",actor,Guid.NewGuid(),detalleCompra:movimiento.IdentificadorDetalleCompra,motivo:motivo,reversion:movimiento.Identificador);}
            compra.Estado="Anulada";compra.MotivoAnulacion=motivo;Auditar(actor,"Anular compra",$"Compra #{compraId}: egreso anulado. {motivo}");return true;});
    }
    public static List<(string Codigo,string Titulo)> Funciones()=>CatalogoGestion.Tablas.Where(t=>!new[]{"detalles-ordenes","detalles-compras","existencias","permisos"}.Contains(t.Ruta)).Select(t=>(t.TablaSql,t.Titulo)).Concat(new[]{("Reportes","Indicadores y cartera"),("CobroOrden","Cobros de órdenes"),("MovimientoInsumo","Movimientos de insumos")}).ToList();
    public async Task<MatrizPermisos> PermisosAsync(int rol,int actor) {
        await ExigirAsync(actor,"Rol","Editar");if(!await db.Usuarios.AnyAsync(u=>u.Identificador==actor&&u.Rol!.Nombre=="Administrador"))throw new UnauthorizedAccessException();
        var nombre=await db.Roles.Where(r=>r.Identificador==rol).Select(r=>r.Nombre).SingleOrDefaultAsync()??throw new ErrorOperacion("El rol no existe.");var actuales=await db.Permisos.Include(p=>p.Funcion).Where(p=>p.IdentificadorRol==rol).ToListAsync();
        return new MatrizPermisos{Rol=rol,NombreRol=nombre,Filas=Funciones().Select(f=>{var p=actuales.FirstOrDefault(p=>p.Funcion!.Nombre==f.Codigo);return new FilaPermiso{Funcion=f.Codigo,Titulo=f.Titulo,Mostrar=p?.Mostrar??false,Guardar=p?.Guardar??false,Modificar=p?.Modificar??false,Eliminar=p?.Eliminar??false};}).ToList()};
    }
    public async Task GuardarPermisosAsync(MatrizPermisos matriz,int actor) {
        if(matriz.Filas.GroupBy(f=>f.Funcion).Any(g=>g.Count()>1))throw new ErrorOperacion("Hay funciones repetidas en el formulario.");await PermisosAsync(matriz.Rol,actor);await Transaccion(async()=>{var actuales=await db.Permisos.Where(p=>p.IdentificadorRol==matriz.Rol).Include(p=>p.Funcion).ToListAsync();foreach(var f in Funciones()){var solicitado=matriz.Filas.SingleOrDefault(p=>p.Funcion==f.Codigo)??new FilaPermiso();var funcion=await db.Funciones.SingleOrDefaultAsync(fu=>fu.Nombre==f.Codigo);if(funcion is null){funcion=new FuncionSistema{Nombre=f.Codigo,Descripcion=f.Titulo};db.Funciones.Add(funcion);await db.SaveChangesAsync();}var permiso=actuales.FirstOrDefault(p=>p.IdentificadorFuncion==funcion.Identificador);if(permiso is null){permiso=new PermisoRol{IdentificadorRol=matriz.Rol,IdentificadorFuncion=funcion.Identificador};db.Permisos.Add(permiso);}permiso.Mostrar=solicitado.Mostrar||solicitado.Guardar||solicitado.Modificar||solicitado.Eliminar;permiso.Guardar=solicitado.Guardar;permiso.Modificar=solicitado.Modificar;permiso.Eliminar=solicitado.Eliminar;}Auditar(actor,"Permisos",$"Rol #{matriz.Rol}: accesos y restricciones actualizados.");return true;});
    }
    public async Task<IndicadoresTaller> IndicadoresAsync(FiltroReporte filtro,int actor) {
        await ExigirAsync(actor,"Reportes");if(filtro.Desde.HasValue&&filtro.Hasta.HasValue&&filtro.Desde.Value.Date>filtro.Hasta.Value.Date)throw new ErrorOperacion("La fecha Desde debe ser anterior o igual a Hasta.");
        var desde=filtro.Desde?.Date;var hasta=filtro.Hasta?.Date.AddDays(1);var usuario=filtro.Usuario is >0?filtro.Usuario:null;
        var ordenes=db.Ordenes.AsNoTracking().Include(o=>o.Cliente).Include(o=>o.UsuarioRegistro).Where(o=>(desde==null||o.Fecha>=desde)&&(hasta==null||o.Fecha<hasta)&&(usuario==null||o.IdentificadorUsuarioRegistro==usuario));
        var lista=await ordenes.OrderByDescending(o=>o.Fecha).ToListAsync();
        var cobros=await db.Cobros.AsNoTracking().Include(c=>c.Usuario).Where(c=>!c.Anulado&&(desde==null||c.Fecha>=desde)&&(hasta==null||c.Fecha<hasta)&&(usuario==null||c.IdentificadorUsuario==usuario)).OrderByDescending(c=>c.Fecha).ToListAsync();
        var compras=await db.Compras.AsNoTracking().Include(c=>c.UsuarioRegistro).Where(c=>c.Estado=="Confirmada"&&(desde==null||(c.FechaPago??c.Fecha)>=desde)&&(hasta==null||(c.FechaPago??c.Fecha)<hasta)&&(usuario==null||c.IdentificadorUsuarioRegistro==usuario)).OrderByDescending(c=>c.FechaPago).ToListAsync();
        var ids=lista.Select(o=>o.Identificador).ToList();var abonos=await db.Cobros.AsNoTracking().Where(c=>!c.Anulado&&ids.Contains(c.IdentificadorOrden)).Select(c=>new{c.IdentificadorOrden,c.Importe}).ToListAsync();
        var modelo=new IndicadoresTaller{Filtro=filtro,Ordenes=lista,Cobros=cobros,Compras=compras,EnEspera=lista.Count(o=>o.Estado=="En espera"),Activas=lista.Count(o=>o.Estado=="Activa"),Terminadas=lista.Count(o=>o.Estado=="Terminada"),TotalOrdenes=lista.Count,Ingresos=cobros.Sum(c=>c.Importe),Egresos=compras.Sum(c=>c.Total),UsuariosActivos=await db.Usuarios.CountAsync(u=>u.Estado=="Activo"),Pendiente=lista.Sum(o=>o.Total)-abonos.Sum(c=>c.Importe),Usuarios=await db.Usuarios.Select(u=>new OpcionRegistro(u.Identificador,u.Nombre)).ToListAsync()};
        var fin=filtro.Hasta?.Date??Ahora.Date;var primerMes=new DateTime(fin.Year,fin.Month,1).AddMonths(-5);for(var i=0;i<6;i++){var mes=primerMes.AddMonths(i);modelo.Meses.Add(new(mes.ToString("MMM yyyy"),cobros.Where(c=>c.Fecha.Year==mes.Year&&c.Fecha.Month==mes.Month).Sum(c=>c.Importe),compras.Where(c=>(c.FechaPago??c.Fecha).Year==mes.Year&&(c.FechaPago??c.Fecha).Month==mes.Month).Sum(c=>c.Total)));}return modelo;
    }
}
