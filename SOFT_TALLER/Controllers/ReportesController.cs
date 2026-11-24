using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;
namespace SOFT_TALLER.Controllers;
[Authorize,Route("reportes")]
public class ReportesController(ServicioOperaciones operaciones,ContextoTaller db):Controller {
    private int Actor=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    [HttpGet("indicadores")] public async Task<IActionResult> Indicadores(FiltroReporte filtro)=>View(await operaciones.IndicadoresAsync(filtro,Actor));
    [HttpGet("cartera")] public async Task<IActionResult> Cartera(FiltroReporte filtro)=>View(await operaciones.IndicadoresAsync(filtro,Actor));
    [HttpGet("historial")] public async Task<IActionResult> Historial(FiltroReporte filtro){await operaciones.ExigirAsync(Actor,"Bitacora");if(filtro.Desde>filtro.Hasta)throw new ErrorOperacion("Revisa el intervalo de fechas.");var fin=filtro.Hasta?.Date.AddDays(1);var inicio=filtro.Desde?.Date;ViewData["Filtro"]=filtro;ViewData["Usuarios"]=await db.Usuarios.Select(u=>new OpcionRegistro(u.Identificador,u.Nombre)).ToListAsync();return View(await db.Bitacora.AsNoTracking().Include(b=>b.Usuario).Where(b=>(inicio==null||b.Fecha>=inicio)&&(fin==null||b.Fecha<fin)&&(filtro.Usuario==null||b.IdentificadorUsuario==filtro.Usuario)).OrderByDescending(b=>b.Identificador).ToListAsync());}
}
