using System.Globalization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Servicios;
using Yarp.ReverseProxy.Configuration;

var constructor = WebApplication.CreateBuilder(args);
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-BO");
constructor.Services.AddControllersWithViews(opciones=>{opciones.ModelBinderProviders.Insert(0,new ProveedorDecimal());opciones.Filters.Add<SOFT_TALLER.Controllers.FiltroOperaciones>();});
constructor.Services.AddAntiforgery(opciones => opciones.HeaderName = "X-Verificacion");
constructor.Services.AddDbContext<ContextoTaller>(opciones => opciones.UseSqlServer(
    constructor.Configuration.GetConnectionString("TallerRios"), servidor => servidor.CommandTimeout(15)));
constructor.Services.AddScoped<ServicioPanel>();
constructor.Services.AddScoped<ServicioGestion>();
constructor.Services.AddScoped<ServicioOperaciones>();
constructor.Services.AddSingleton<GeneradorExcelProforma>();
constructor.Services.AddScoped<ServicioProformas>();
constructor.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(opciones=>{
    opciones.LoginPath="/Acceso/Iniciar";opciones.AccessDeniedPath="/Acceso/Denegado";
    opciones.Cookie.Name="TallerRios.Respaldo";opciones.Cookie.HttpOnly=true;
    opciones.Cookie.SameSite=SameSiteMode.Lax;opciones.ExpireTimeSpan=TimeSpan.FromHours(8);
});
constructor.Services.AddReverseProxy().LoadFromMemory(
    [new RouteConfig { RouteId = "asistente", ClusterId = "api-taller", Match = new RouteMatch { Path = "/api/asistente/{**ruta}" } }],
    [new ClusterConfig { ClusterId = "api-taller", Destinations = new Dictionary<string, DestinationConfig> {
        ["servicio-local"] = new() { Address = constructor.Configuration["ApiTaller:Direccion"] ?? "http://127.0.0.1:5023/" }
    } }]);

var aplicacion = constructor.Build();
if (!aplicacion.Environment.IsDevelopment()) aplicacion.UseExceptionHandler("/Inicio/Error");
aplicacion.UseStaticFiles();
aplicacion.UseRouting();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.MapReverseProxy(conducto => conducto.Use(async (contexto, siguiente) => {
    if (HttpMethods.IsPost(contexto.Request.Method)) {
        try { await contexto.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(contexto); }
        catch (AntiforgeryValidationException) {
            contexto.Response.StatusCode = 400;
            await contexto.Response.WriteAsJsonAsync(new { mensaje = "Actualiza la página antes de enviar la consulta." });
            return;
        }
        if(contexto.User.Identity?.IsAuthenticated!=true){contexto.Response.StatusCode=401;await contexto.Response.WriteAsJsonAsync(new{mensaje="Inicia sesión para utilizar el asistente."});return;}
    }
    await siguiente();
}));
aplicacion.MapControllerRoute(name: "principal", pattern: "{controller=Inicio}/{action=Panel}/{id?}");
aplicacion.Run();
