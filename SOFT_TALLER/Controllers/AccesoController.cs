using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
namespace SOFT_TALLER.Controllers;
public class AccesoController(ContextoTaller contexto):Controller {
    private async Task EntrarAsync(UsuarioSistema usuario,string rol) => await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,usuario.Identificador.ToString()),new Claim(ClaimTypes.Name,usuario.Nombre),new Claim(ClaimTypes.Role,rol)],CookieAuthenticationDefaults.AuthenticationScheme)));
    [HttpGet]
    public async Task<IActionResult> Iniciar(string? returnUrl) {
        if(!await contexto.Usuarios.AnyAsync()) return RedirectToAction(nameof(Configurar));
        ViewData["Destino"]=Url.IsLocalUrl(returnUrl)?returnUrl:"/";return View(new ModeloAcceso());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Iniciar(ModeloAcceso modelo,string? destino) {
        var usuario=await contexto.Usuarios.FirstOrDefaultAsync(usuario=>usuario.Nombre==modelo.Usuario);
        var valido=usuario is not null && usuario.Estado.Trim().Equals("Activo",StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(modelo.Clave);
        if(valido) try {valido=new PasswordHasher<UsuarioSistema>().VerifyHashedPassword(usuario!,usuario!.ClaveCifrada,modelo.Clave)!=PasswordVerificationResult.Failed;}catch(FormatException){valido=false;}
        if(!valido){ModelState.AddModelError("","Usuario o contraseña incorrectos.");ViewData["Destino"]=destino;modelo.Clave="";return View(modelo);}
        var rol=await contexto.Roles.Where(rol=>rol.Identificador==usuario!.IdentificadorRol).Select(rol=>rol.Nombre).SingleAsync();
        await EntrarAsync(usuario!,rol);return LocalRedirect(Url.IsLocalUrl(destino)?destino!:"/");
    }
    [HttpGet]
    public async Task<IActionResult> Configurar() => await contexto.Usuarios.AnyAsync()?RedirectToAction(nameof(Iniciar)):View(new ModeloAcceso());
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Configurar(ModeloAcceso modelo) {
        if(await contexto.Usuarios.AnyAsync()) return RedirectToAction(nameof(Iniciar));
        if(string.IsNullOrWhiteSpace(modelo.Usuario)||modelo.Usuario.Trim().Length>50) ModelState.AddModelError("","Escribe un usuario de hasta 50 caracteres.");
        if(string.IsNullOrEmpty(modelo.Clave)||modelo.Clave.Length<8||modelo.Clave.Length>128) ModelState.AddModelError("","La contraseña debe tener entre 8 y 128 caracteres.");
        if(string.IsNullOrWhiteSpace(modelo.Correo)||modelo.Correo.Length>100||!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(modelo.Correo)) ModelState.AddModelError("","Escribe un correo válido de hasta 100 caracteres.");
        if(string.IsNullOrWhiteSpace(modelo.NombreTaller)||modelo.NombreTaller.Length>20) ModelState.AddModelError("","El nombre del taller debe tener hasta 20 caracteres.");
        if(string.IsNullOrWhiteSpace(modelo.Direccion)||modelo.Direccion.Length>100) ModelState.AddModelError("","Escribe una dirección de hasta 100 caracteres.");
        if(!decimal.TryParse(modelo.DocumentoTributario,NumberStyles.None,CultureInfo.InvariantCulture,out var nit)||nit<=0) ModelState.AddModelError("","El NIT o RUC debe contener cifras válidas.");
        if(!decimal.TryParse(modelo.Telefono,NumberStyles.None,CultureInfo.InvariantCulture,out var telefono)||telefono<=0||telefono>=10_000_000_000) ModelState.AddModelError("","El teléfono debe contener hasta diez cifras.");
        if(!ModelState.IsValid){modelo.Clave="";return View(modelo);}
        await using var transaccion=await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if(await contexto.Usuarios.AnyAsync()) return RedirectToAction(nameof(Iniciar));
        var rol=await contexto.Roles.FirstOrDefaultAsync(rol=>rol.Nombre=="Administrador");
        if(rol is null){rol=new RolUsuario{Nombre="Administrador",Descripcion="Administración de la gestión integral"};contexto.Roles.Add(rol);}
        var taller=new Taller{Nombre=modelo.NombreTaller.Trim(),DocumentoTributario=nit,Direccion=modelo.Direccion.Trim(),Telefono=telefono};contexto.Talleres.Add(taller);
        await contexto.SaveChangesAsync();
        var usuario=new UsuarioSistema{Nombre=modelo.Usuario.Trim(),Correo=modelo.Correo.Trim(),Estado="Activo",IdentificadorTaller=taller.Identificador,IdentificadorRol=rol.Identificador};
        usuario.ClaveCifrada=new PasswordHasher<UsuarioSistema>().HashPassword(usuario,modelo.Clave);contexto.Usuarios.Add(usuario);await contexto.SaveChangesAsync();
        var fecha=DateTime.UtcNow.AddHours(-4);contexto.Bitacora.Add(new EntradaBitacora{Descripcion="Configuración inicial de la gestión integral",Accion="Configurar",Fecha=fecha,Hora=fecha,IdentificadorUsuario=usuario.Identificador});
        await contexto.SaveChangesAsync();await transaccion.CommitAsync();await EntrarAsync(usuario,rol.Nombre);return Redirect("/");
    }
    [Authorize,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir(){await HttpContext.SignOutAsync();return Redirect("/");}
    public IActionResult Denegado()=>View();
}
