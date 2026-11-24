using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;

namespace SOFT_TALLER.Controllers;

[Authorize,Route("operaciones/ordenes/{id:int}/proforma")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ProformasController(ContextoTaller db,ServicioOperaciones operaciones,ServicioProformas proformas):Controller {
    private int Actor=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    private async Task Permitir() {await operaciones.ExigirAsync(Actor,"OrdenDeTrab");await operaciones.ExigirAsync(Actor,"CobroOrden");}
    private async Task<ProformaOrden?> Leer(int id)=>await db.Proformas.AsNoTracking().SingleOrDefaultAsync(p=>p.IdentificadorOrden==id);
    [HttpGet("")]
    public async Task<IActionResult> Ver(int id) {await Permitir();var documento=await Leer(id);return documento is null?NotFound("Esta orden todavía no tiene proforma guardada."):View(ServicioProformas.Leer(documento));}
    [HttpGet("excel")]
    public async Task<IActionResult> Excel(int id) {await Permitir();var documento=await Leer(id);if(documento is null)return NotFound();var archivo=documento.VersionFormato>=2?documento.ArchivoExcel:GeneradorExcelProforma.CopiaConMargen(documento.ArchivoExcel);return File(archivo,"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"Proforma_PR-{id:000000}_OT-{id:0000}.xlsx");}
    [HttpGet("logo")]
    public async Task<IActionResult> Logo(int id) {await Permitir();var documento=await Leer(id);return documento is null?NotFound():File(documento.LogoPng,"image/png");}
    // Permite emitir por primera vez órdenes que ya estaban terminadas antes de esta actualización.
    [HttpPost("emitir"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Emitir(int id) {
        await Permitir();await operaciones.ExigirAsync(Actor,"OrdenDeTrab","Editar");
        await using var transaccion=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var orden=await db.Ordenes.SingleOrDefaultAsync(o=>o.Identificador==id);
        if(orden is null)return NotFound();
        await proformas.GuardarCierreAsync(orden,Actor,posterior:true);await db.SaveChangesAsync();await transaccion.CommitAsync();
        return Redirect($"/operaciones/ordenes/{id}/proforma");
    }
}
