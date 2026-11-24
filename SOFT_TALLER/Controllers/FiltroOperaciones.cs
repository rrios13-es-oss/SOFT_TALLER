using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Data.Common;
using SOFT_TALLER.Modelos;
namespace SOFT_TALLER.Controllers;
public class FiltroOperaciones(ILogger<FiltroOperaciones> registro):IExceptionFilter,IActionFilter {
    private static string Volver(HttpRequest solicitud,IUrlHelper url) {
        if(HttpMethods.IsPost(solicitud.Method)&&Uri.TryCreate(solicitud.Headers.Referer,UriKind.Absolute,out var origen)&&origen.Authority==solicitud.Host.Value&&url.IsLocalUrl(origen.PathAndQuery))return origen.PathAndQuery;
        return solicitud.Path.StartsWithSegments("/reportes")?"/reportes/indicadores":"/";
    }
    public void OnException(ExceptionContext contexto) {
        if(contexto.Exception is UnauthorizedAccessException){contexto.Result=new ForbidResult();contexto.ExceptionHandled=true;return;}
        if(contexto.Exception is not (ErrorOperacion or DbUpdateException or DbException))return;
        if(contexto.Exception is DbUpdateException or DbException)registro.LogWarning(contexto.Exception,"Operación no guardada; se revirtió la transacción.");
        if(!HttpMethods.IsPost(contexto.HttpContext.Request.Method)&&contexto.Exception is not ErrorOperacion){contexto.Result=new ObjectResult("No fue posible consultar la base de datos. Vuelve a intentarlo."){StatusCode=503};contexto.ExceptionHandled=true;return;}
        var servicios=contexto.HttpContext.RequestServices;
        servicios.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(contexto.HttpContext)["Error"]=contexto.Exception is ErrorOperacion?contexto.Exception.Message:"La operación no se guardó. Revisa si ya fue registrada y vuelve a intentarlo.";
        contexto.Result=new RedirectResult(Volver(contexto.HttpContext.Request,servicios.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(contexto)));contexto.ExceptionHandled=true;
    }
    public void OnActionExecuting(ActionExecutingContext contexto) {
        if(contexto.Controller is OperacionesController controlador&&HttpMethods.IsPost(controlador.Request.Method)&&!controlador.ModelState.IsValid){controlador.TempData["Error"]="Revisa los datos del formulario y sus formatos.";contexto.Result=new RedirectResult(Volver(controlador.Request,controlador.Url));}
    }
    public void OnActionExecuted(ActionExecutedContext contexto){}
}
