using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;
namespace SOFT_TALLER.Controllers;
[Authorize]
public class InicioController(ServicioOperaciones operaciones):Controller {
    private int Actor=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    [HttpGet("/"),HttpGet("/Inicio/Panel"),HttpGet("/Home/Index")]
    public async Task<IActionResult> Panel(FiltroReporte filtro) {
        ViewData["PuedeRegistrarOrden"]=await operaciones.PuedeAsync(Actor,"OrdenDeTrab","Registrar");
        return View(await operaciones.PuedeAsync(Actor,"Reportes")?await operaciones.IndicadoresAsync(filtro,Actor):null);
    }
    [HttpGet("/modulos/{modulo}")]
    public IActionResult Modulo(string modulo){var definicion=ModulosGestion.Modulos.SingleOrDefault(m=>m.Ruta==modulo);return definicion is null?NotFound():View(definicion);}
    public IActionResult Reportes()=>Redirect("/reportes/indicadores");
    [HttpGet("/consultas/{modulo}")] public IActionResult Consulta(string modulo)=>Redirect(modulo switch{"ordenes"=>"/operaciones/ordenes","compras"=>"/operaciones/compras","inventario"=>"/operaciones/insumos","chatas"=>"/gestion/remolques",_=>"/gestion/"+modulo});
    public IActionResult Tecnologias()=>View();
    public IActionResult Asistente()=>View();
    [AllowAnonymous,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]public IActionResult Error()=>View(new ModeloError{IdentificadorSolicitud=Activity.Current?.Id??HttpContext.TraceIdentifier});
}
