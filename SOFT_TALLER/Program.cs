using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Servicios;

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

var aplicacion = constructor.Build();
if (!aplicacion.Environment.IsDevelopment()) aplicacion.UseExceptionHandler("/Inicio/Error");
aplicacion.UseStaticFiles();
aplicacion.UseRouting();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.MapControllerRoute(name: "principal", pattern: "{controller=Inicio}/{action=Panel}/{id?}");
aplicacion.Run();
