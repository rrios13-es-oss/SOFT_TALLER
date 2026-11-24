using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace SOFT_TALLER.Datos;
public class ProveedorDecimal:IModelBinderProvider {
    public IModelBinder? GetBinder(ModelBinderProviderContext contexto)=>contexto.Metadata.ModelType==typeof(decimal)||contexto.Metadata.ModelType==typeof(decimal?)?new EnlaceDecimal():null;
}
public class EnlaceDecimal:IModelBinder {
    public Task BindModelAsync(ModelBindingContext contexto) {
        var valor=contexto.ValueProvider.GetValue(contexto.ModelName);
        if(valor==ValueProviderResult.None)return Task.CompletedTask;
        contexto.ModelState.SetModelValue(contexto.ModelName,valor);
        var texto=(valor.FirstValue??"").Trim();
        if(texto.Length==0&&contexto.ModelType==typeof(decimal?)){contexto.Result=ModelBindingResult.Success(null);return Task.CompletedTask;}
        if(texto.Contains(',')&&!texto.Contains('.'))texto=texto.Replace(',','.');
        if(decimal.TryParse(texto,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var numero))contexto.Result=ModelBindingResult.Success(numero);
        else contexto.ModelState.TryAddModelError(contexto.ModelName,"Revisa el número y sus decimales.");
        return Task.CompletedTask;
    }
}
