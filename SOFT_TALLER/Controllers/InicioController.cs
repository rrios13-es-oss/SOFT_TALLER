using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;

namespace SOFT_TALLER.Controllers;

public class InicioController(ServicioPanel servicio) : Controller {
    [HttpGet("/modulos/{modulo}")]
    public IActionResult Modulo(string modulo) {
        var definicion=ModulosGestion.Modulos.FirstOrDefault(elemento=>elemento.Ruta==modulo);
        return definicion is null?NotFound():View(definicion);
    }
    public async Task<IActionResult> Reportes(CancellationToken cancelacion)=>View("Panel",await servicio.ObtenerAsync(cancelacion));
    [HttpGet("/"), HttpGet("/Inicio/Panel"), HttpGet("/Home/Index")]
    public async Task<IActionResult> Panel(CancellationToken cancelacion) => View(await servicio.ObtenerAsync(cancelacion));
    [HttpGet("/consultas/{modulo}")]
    public async Task<IActionResult> Consulta(string modulo, CancellationToken cancelacion) {
        var destino=modulo.ToLowerInvariant() switch {"chatas"=>"remolques","inventario"=>"existencias","ordenes"=>"ordenes","clientes"=>"clientes","compras"=>"compras","personal"=>"personal","servicios"=>"servicios",_=>null};
        await Task.CompletedTask;
        return destino is null?NotFound():Redirect("/gestion/"+destino);
    }
    public IActionResult Tecnologias() => View();
    public IActionResult Asistente() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ModeloError { IdentificadorSolicitud = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
