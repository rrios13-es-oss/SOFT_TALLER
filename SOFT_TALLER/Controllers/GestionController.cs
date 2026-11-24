using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;
namespace SOFT_TALLER.Controllers;
[Authorize]
public class GestionController(ServicioGestion servicio):Controller {
    private int Responsable=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var identificador)?identificador:0;
    [HttpGet("/gestion/{tabla}")]
    public async Task<IActionResult> Consultar(string tabla) {
        var destinos=new Dictionary<string,string>{{"ordenes","/operaciones/ordenes"},{"detalles-ordenes","/operaciones/ordenes"},{"insumos","/operaciones/insumos"},{"existencias","/operaciones/insumos"},{"compras","/operaciones/compras"},{"detalles-compras","/operaciones/compras"},{"permisos","/gestion/roles"},{"bitacora","/reportes/historial"}};
        if(destinos.TryGetValue(tabla,out var destino))return Redirect(destino);
        var definicion=CatalogoGestion.Buscar(tabla); if(definicion is null) return NotFound();
        if(!await servicio.PuedeAsync(Responsable,definicion,false)) return Forbid();
        var registros=await servicio.ConsultarAsync(definicion);
        return View(new ModeloConsultaGestion{Tabla=definicion,Filas=registros.Take(200).Select(fila=>fila.Select(ServicioGestion.Formatear).ToArray()).ToList(),HayMas=registros.Count>200,PuedeEditar=definicion.Editable&&await servicio.PuedeAsync(Responsable,definicion,true),PuedeRegistrar=definicion.Editable&&await servicio.PuedeAsync(Responsable,definicion,true,true)});
    }
    [HttpGet("/gestion/{tabla}/registrar"),HttpGet("/gestion/{tabla}/editar/{identificador:int}")]
    public async Task<IActionResult> Formulario(string tabla,int identificador=0,string? regresar=null,int? cliente=null,int? remolque=null) {
        var definicion=CatalogoGestion.Buscar(tabla);if(definicion is null) return NotFound();
        if(!definicion.Editable||!await servicio.PuedeAsync(Responsable,definicion,true,identificador==0)) return Forbid();
        if(new[]{"ordenes","detalles-ordenes","compras","detalles-compras","existencias"}.Contains(tabla))return Redirect(tabla.Contains("compra")?"/operaciones/compras":tabla=="existencias"?"/operaciones/insumos":"/operaciones/ordenes");
        try {var modelo=await servicio.FormularioAsync(definicion,identificador);modelo.Regresar=regresar is not null&&Url.IsLocalUrl(regresar)?regresar:null;if(identificador==0){if(tabla=="remolques"&&cliente.HasValue)modelo.Valores["IdentificadorCliente"]=cliente.Value.ToString();if(tabla=="semirremolques"&&remolque.HasValue)modelo.Valores["IdentificadorRemolque"]=remolque.Value.ToString();}return View(modelo);}catch(KeyNotFoundException){return NotFound();}
    }
    [HttpPost("/gestion/{tabla}/guardar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(string tabla,int identificador,Dictionary<string,string> valores,string? claveNueva,string? regresar=null) {
        var definicion=CatalogoGestion.Buscar(tabla);if(definicion is null) return NotFound();
        var errores=await servicio.GuardarAsync(definicion,identificador,valores,claveNueva,Responsable);
        if(errores.Count==0){TempData["Aviso"]="El registro se guardó y la operación quedó en la bitácora.";if(regresar is not null&&Url.IsLocalUrl(regresar)){
            if(identificador==0&&tabla is "clientes" or "remolques" or "semirremolques"){
                var codigo=servicio.UltimoIdentificadorGuardado?.ToString();
                if(codigo is not null)TempData[tabla=="clientes"?"ClienteNuevo":tabla=="remolques"?"RemolqueNuevo":"SemiNuevo"]=codigo;
            }
            return Redirect(regresar);
        }return Redirect($"/gestion/{tabla}");}
        foreach(var error in errores) ModelState.AddModelError("",error);
        var formulario=await servicio.FormularioAsync(definicion,identificador);formulario.Valores=valores;formulario.Regresar=regresar is not null&&Url.IsLocalUrl(regresar)?regresar:null;
        return View("Formulario",formulario);
    }
}
