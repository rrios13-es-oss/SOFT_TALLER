using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;
namespace SOFT_TALLER.Controllers;
[Authorize,Route("operaciones")]
public class OperacionesController(ContextoTaller db,ServicioOperaciones operaciones):Controller {
    private int Actor=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    private IActionResult Listo(string ruta,string mensaje="La operación se guardó y quedó en el historial."){TempData["Aviso"]=mensaje;return Redirect(ruta);}
    [HttpGet("ordenes")]
    public async Task<IActionResult> Ordenes(string? estado,int? cliente,int? remolque,int? semi) {
        await operaciones.ExigirAsync(Actor,"OrdenDeTrab");
        var consulta=db.Ordenes.AsNoTracking().Include(o=>o.Cliente).Include(o=>o.Remolque).Include(o=>o.Semirremolque).Include(o=>o.Trabajador).Where(o=>(cliente==null||o.IdentificadorCliente==cliente)&&(remolque==null||o.IdentificadorRemolque==remolque)&&(semi==null||o.IdentificadorSemirremolque==semi));
        var lista=await consulta.OrderByDescending(o=>o.Fecha).ToListAsync();ViewData["Estado"]=estado??"Todas";ViewData["Registrar"]=await operaciones.PuedeAsync(Actor,"OrdenDeTrab","Registrar");ViewData["Conteos"]=new[]{lista.Count(o=>o.Estado=="En espera"),lista.Count(o=>o.Estado=="Activa"),lista.Count(o=>o.Estado=="Terminada")};
        return View(estado is "En espera" or "Activa" or "Terminada"?lista.Where(o=>o.Estado==estado).ToList():lista);
    }
    [HttpGet("ordenes/nueva")]
    public async Task<IActionResult> NuevaOrden(int? cliente,int? remolque,int? semi) {
        await operaciones.ExigirAsync(Actor,"OrdenDeTrab","Registrar");
        var datos=new SolicitudOrden{Cliente=cliente??0,Remolque=remolque,Semirremolque=semi};
        if(TempData["ClienteNuevo"] is string cn&&int.TryParse(cn,out var cli)){datos.Cliente=cli;datos.Remolque=null;datos.Semirremolque=null;}
        if(TempData["RemolqueNuevo"] is string rn&&int.TryParse(rn,out var rem)){datos.Remolque=rem;datos.Cliente=await db.Remolques.Where(r=>r.Identificador==rem).Select(r=>r.IdentificadorCliente).SingleAsync();}
        if(TempData["SemiNuevo"] is string sn&&int.TryParse(sn,out var sm)){var unidad=await db.Semirremolques.Include(s=>s.Remolque).SingleAsync(s=>s.Identificador==sm);datos.Semirremolque=sm;datos.Remolque=unidad.IdentificadorRemolque;datos.Cliente=unidad.Remolque!.IdentificadorCliente;}
        return View(new FormularioOrden{Datos=datos,Clientes=await db.Clientes.AsNoTracking().OrderBy(c=>c.Nombre).ToListAsync(),Remolques=await db.Remolques.AsNoTracking().ToListAsync(),Semirremolques=await db.Semirremolques.AsNoTracking().ToListAsync(),Personal=await db.Trabajadores.AsNoTracking().ToListAsync()});
    }
    [HttpPost("ordenes/crear"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearOrden(SolicitudOrden datos)=>Listo("/operaciones/ordenes/"+await operaciones.CrearOrdenAsync(datos,Actor));
    [HttpGet("ordenes/{id:int}")]
    public async Task<IActionResult> Orden(int id) {
        await operaciones.ExigirAsync(Actor,"OrdenDeTrab");var orden=await db.Ordenes.AsNoTracking().Include(o=>o.Cliente).Include(o=>o.Remolque).Include(o=>o.Semirremolque).Include(o=>o.Trabajador).SingleOrDefaultAsync(o=>o.Identificador==id);if(orden is null)return NotFound();
        var ficha=new FichaOrden{Orden=orden,Servicios=await db.DetallesOrdenes.AsNoTracking().Include(d=>d.Servicio).Where(d=>d.IdentificadorOrden==id).OrderBy(d=>d.Identificador).ToListAsync(),PuedeEditar=await operaciones.PuedeAsync(Actor,"OrdenDeTrab","Editar"),PuedeCobrar=await operaciones.PuedeAsync(Actor,"CobroOrden","Registrar"),PuedeConsumir=await operaciones.PuedeAsync(Actor,"MovimientoInsumo","Registrar"),PuedeAnular=await operaciones.PuedeAsync(Actor,"OrdenDeTrab","Anular")};
        ViewData["VerCobros"]=await operaciones.PuedeAsync(Actor,"CobroOrden");ViewData["AnularCobro"]=await operaciones.PuedeAsync(Actor,"CobroOrden","Anular");ViewData["AnularConsumo"]=await operaciones.PuedeAsync(Actor,"MovimientoInsumo","Anular");
        ViewData["TieneProforma"]=await db.Proformas.AnyAsync(p=>p.IdentificadorOrden==id);
        if((bool)ViewData["VerCobros"]!)ficha.Cobros=await db.Cobros.AsNoTracking().Include(c=>c.Usuario).Where(c=>c.IdentificadorOrden==id).OrderByDescending(c=>c.Fecha).ToListAsync();
        if(await operaciones.PuedeAsync(Actor,"MovimientoInsumo"))ficha.Movimientos=await db.Movimientos.AsNoTracking().Include(m=>m.Existencia)!.ThenInclude(e=>e!.Insumo).Include(m=>m.Existencia)!.ThenInclude(e=>e!.Almacen).Where(m=>m.IdentificadorOrden==id).OrderByDescending(m=>m.Fecha).ToListAsync();
        if(ficha.PuedeEditar)ficha.CatalogoServicios=await db.Servicios.AsNoTracking().Include(s=>s.Categoria).OrderBy(s=>s.Nombre).ToListAsync();
        if(ficha.PuedeConsumir)ficha.Existencias=await db.Existencias.AsNoTracking().Include(e=>e.Insumo).Include(e=>e.Almacen).ToListAsync();
        if(await operaciones.PuedeAsync(Actor,"Bitacora"))ficha.Historial=await db.Bitacora.AsNoTracking().Include(b=>b.Usuario).Where(b=>b.Descripcion.StartsWith("Orden #"+id+":")).OrderByDescending(b=>b.Identificador).ToListAsync();return View(ficha);
    }
    [HttpPost("ordenes/{id:int}/estado"),ValidateAntiForgeryToken] public async Task<IActionResult> Estado(int id,string estado){await operaciones.EstadoOrdenAsync(id,estado,Actor);return Listo($"/operaciones/ordenes/{id}",estado=="Terminada"?"Orden terminada. La proforma y su Excel quedaron guardados; puedes descargarlos o imprimirlos.":"La orden está activa.");}
    [HttpPost("ordenes/{id:int}/servicio"),ValidateAntiForgeryToken] public async Task<IActionResult> Servicio(int id,int servicio,decimal cantidad,decimal? precio,Guid codigo){await operaciones.AgregarServicioAsync(id,servicio,cantidad,precio,codigo,Actor);return Listo($"/operaciones/ordenes/{id}#servicios");}
    [HttpPost("ordenes/{id:int}/servicio/anular"),ValidateAntiForgeryToken] public async Task<IActionResult> AnularServicio(int id,int detalle,string motivo){await operaciones.AnularServicioAsync(id,detalle,motivo,Actor);return Listo($"/operaciones/ordenes/{id}#servicios");}
    [HttpPost("ordenes/{id:int}/consumir"),ValidateAntiForgeryToken] public async Task<IActionResult> Consumir(int id,int existencia,decimal cantidad,Guid codigo){await operaciones.ConsumirAsync(id,existencia,cantidad,codigo,Actor);return Listo($"/operaciones/ordenes/{id}#insumos");}
    [HttpPost("ordenes/{id:int}/consumo/anular"),ValidateAntiForgeryToken] public async Task<IActionResult> AnularConsumo(int id,int movimiento,string motivo){await operaciones.RevertirConsumoAsync(id,movimiento,motivo,Actor);return Listo($"/operaciones/ordenes/{id}#insumos");}
    [HttpPost("ordenes/{id:int}/cobrar"),ValidateAntiForgeryToken] public async Task<IActionResult> Cobrar(int id,decimal importe,string medio,string? referencia,Guid codigo){await operaciones.CobrarAsync(id,importe,medio,referencia??"",codigo,Actor);return Listo($"/operaciones/ordenes/{id}#cobros");}
    [HttpPost("ordenes/{id:int}/cobro/anular"),ValidateAntiForgeryToken] public async Task<IActionResult> AnularCobro(int id,int cobro,string motivo){await operaciones.AnularCobroAsync(id,cobro,motivo,Actor);return Listo($"/operaciones/ordenes/{id}#cobros");}
    [HttpGet("insumos")] public async Task<IActionResult> Insumos(){await operaciones.ExigirAsync(Actor,"Insumo");ViewData["Existencias"]=await db.Existencias.AsNoTracking().ToListAsync();ViewData["Registrar"]=await operaciones.PuedeAsync(Actor,"Insumo","Registrar");return View(await db.Insumos.AsNoTracking().OrderBy(i=>i.Nombre).ToListAsync());}
    [HttpGet("insumos/{id:int}")] public async Task<IActionResult> Insumo(int id){await operaciones.ExigirAsync(Actor,"Insumo");var insumo=await db.Insumos.AsNoTracking().SingleOrDefaultAsync(i=>i.Identificador==id);if(insumo is null)return NotFound();return View(new FichaInsumo{Insumo=insumo,Existencias=await db.Existencias.AsNoTracking().Include(e=>e.Almacen).Where(e=>e.IdentificadorInsumo==id).ToListAsync(),Almacenes=await db.Almacenes.AsNoTracking().ToListAsync(),Movimientos=await db.Movimientos.AsNoTracking().Include(m=>m.Existencia)!.ThenInclude(e=>e!.Almacen).Include(m=>m.Usuario).Where(m=>m.Existencia!.IdentificadorInsumo==id).OrderByDescending(m=>m.Identificador).ToListAsync(),PuedeEditar=await operaciones.PuedeAsync(Actor,"MovimientoInsumo","Editar")});}
    [HttpPost("insumos/{id:int}/existencia"),ValidateAntiForgeryToken] public async Task<IActionResult> Existencia(int id,int almacen,decimal cantidad,decimal minimo,string motivo,Guid codigo){await operaciones.ExistenciaAsync(id,almacen,cantidad,minimo,motivo,codigo,Actor);return Listo($"/operaciones/insumos/{id}");}
    [HttpGet("compras")] public async Task<IActionResult> Compras(){await operaciones.ExigirAsync(Actor,"Compra");ViewData["Registrar"]=await operaciones.PuedeAsync(Actor,"Compra","Registrar");return View(await db.Compras.AsNoTracking().OrderByDescending(c=>c.Fecha).ToListAsync());}
    [HttpGet("compras/nueva")] public async Task<IActionResult> NuevaCompra(){await operaciones.ExigirAsync(Actor,"Compra","Registrar");return View();}
    [HttpPost("compras/crear"),ValidateAntiForgeryToken] public async Task<IActionResult> CrearCompra(string tipo,string descripcion,DateTime fecha,decimal comprobante,Guid codigo)=>Listo("/operaciones/compras/"+await operaciones.CrearCompraAsync(tipo,descripcion,fecha,comprobante,codigo,Actor));
    [HttpGet("compras/{id:int}")] public async Task<IActionResult> Compra(int id){await operaciones.ExigirAsync(Actor,"Compra");var compra=await db.Compras.AsNoTracking().SingleOrDefaultAsync(c=>c.Identificador==id);if(compra is null)return NotFound();return View(new FichaCompra{Compra=compra,Detalles=await db.DetallesCompras.AsNoTracking().Include(d=>d.Insumo).Include(d=>d.Almacen).Where(d=>d.IdentificadorCompra==id).ToListAsync(),Insumos=await db.Insumos.AsNoTracking().ToListAsync(),Almacenes=await db.Almacenes.AsNoTracking().ToListAsync(),PuedeEditar=await operaciones.PuedeAsync(Actor,"Compra","Editar"),PuedeAnular=await operaciones.PuedeAsync(Actor,"Compra","Anular")});}
    [HttpPost("compras/{id:int}/detalle"),ValidateAntiForgeryToken] public async Task<IActionResult> Detalle(int id,int? insumo,int? almacen,string? concepto,decimal cantidad,decimal precio,Guid codigo){await operaciones.DetalleCompraAsync(id,insumo,almacen,concepto??"",cantidad,precio,codigo,Actor);return Listo($"/operaciones/compras/{id}");}
    [HttpPost("compras/{id:int}/detalle/anular"),ValidateAntiForgeryToken] public async Task<IActionResult> AnularDetalle(int id,int detalle,string motivo){await operaciones.AnularDetalleCompraAsync(id,detalle,motivo,Actor);return Listo($"/operaciones/compras/{id}");}
    [HttpPost("compras/{id:int}/confirmar"),ValidateAntiForgeryToken] public async Task<IActionResult> Confirmar(int id){await operaciones.ConfirmarCompraAsync(id,Actor);return Listo($"/operaciones/compras/{id}","Compra confirmada: se registró el egreso y, si corresponde, la entrada de insumos.");}
    [HttpPost("compras/{id:int}/anular"),ValidateAntiForgeryToken] public async Task<IActionResult> AnularCompra(int id,string motivo){await operaciones.AnularCompraAsync(id,motivo,Actor);return Listo($"/operaciones/compras/{id}");}
    [HttpGet("roles/{id:int}/permisos")] public async Task<IActionResult> Permisos(int id)=>View(await operaciones.PermisosAsync(id,Actor));
    [HttpPost("roles/{id:int}/permisos"),ValidateAntiForgeryToken] public async Task<IActionResult> Permisos(int id,MatrizPermisos modelo){modelo.Rol=id;await operaciones.GuardarPermisosAsync(modelo,Actor);return Listo($"/operaciones/roles/{id}/permisos");}
}
