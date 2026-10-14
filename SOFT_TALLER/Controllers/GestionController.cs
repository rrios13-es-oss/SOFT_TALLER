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
        var definicion=CatalogoGestion.Buscar(tabla); if(definicion is null) return NotFound();
        if(!await servicio.PuedeAsync(Responsable,definicion,false)) return Forbid();
        var registros=await servicio.ConsultarAsync(definicion);
        return View(new ModeloConsultaGestion{Tabla=definicion,Filas=registros.Take(200).Select(fila=>fila.Select(ServicioGestion.Formatear).ToArray()).ToList(),HayMas=registros.Count>200,PuedeEditar=definicion.Editable&&await servicio.PuedeAsync(Responsable,definicion,true),PuedeRegistrar=definicion.Editable&&await servicio.PuedeAsync(Responsable,definicion,true,true)});
    }
    [HttpGet("/gestion/{tabla}/registrar"),HttpGet("/gestion/{tabla}/editar/{identificador:int}")]
    public async Task<IActionResult> Formulario(string tabla,int identificador=0) {
        var definicion=CatalogoGestion.Buscar(tabla);if(definicion is null) return NotFound();
        if(!definicion.Editable||!await servicio.PuedeAsync(Responsable,definicion,true,identificador==0)) return Forbid();
        try {return View(await servicio.FormularioAsync(definicion,identificador));}catch(KeyNotFoundException){return NotFound();}
    }
    [HttpPost("/gestion/{tabla}/guardar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(string tabla,int identificador,Dictionary<string,string> valores,string? claveNueva) {
        var definicion=CatalogoGestion.Buscar(tabla);if(definicion is null) return NotFound();
        var errores=await servicio.GuardarAsync(definicion,identificador,valores,claveNueva,Responsable);
        if(errores.Count==0){TempData["Aviso"]="El registro se guardó y la operación quedó en la bitácora.";return Redirect($"/gestion/{tabla}");}
        foreach(var error in errores) ModelState.AddModelError("",error);
        var formulario=await servicio.FormularioAsync(definicion,identificador);formulario.Valores=valores;
        return View("Formulario",formulario);
    }
}
