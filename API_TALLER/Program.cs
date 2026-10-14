using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.RateLimiting;
using API_TALLER.Modelos;

var constructor = WebApplication.CreateBuilder(args);
constructor.WebHost.ConfigureKestrel(opciones => opciones.Limits.MaxRequestBodySize = 16_384);
constructor.Services.AddHttpClient("DeepSeek", cliente => {
    cliente.BaseAddress = new Uri("https://api.deepseek.com/");
    cliente.Timeout = TimeSpan.FromSeconds(45);
});
constructor.Services.AddRateLimiter(opciones => {
    opciones.RejectionStatusCode = 429;
    opciones.AddPolicy("consultas", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
    opciones.OnRejected = async (contexto, cancelacion) => await contexto.HttpContext.Response.WriteAsJsonAsync(new { mensaje = "Espera un minuto antes de hacer otra consulta." }, cancelacion);
});
var aplicacion = constructor.Build();
aplicacion.UseRateLimiter();
aplicacion.MapGet("/api/asistente/estado", (IConfiguration configuracion) => Results.Ok(new {
    disponible = !string.IsNullOrWhiteSpace(configuracion["DeepSeek:ClaveApi"]),
    mensaje = string.IsNullOrWhiteSpace(configuracion["DeepSeek:ClaveApi"]) ? "El asistente está pendiente de activación." : "Asistente disponible."
}));
aplicacion.MapPost("/api/asistente/conversar", async (ConsultaAsistente solicitud, IConfiguration configuracion, IHttpClientFactory fabrica, ILogger<Program> registro, CancellationToken cancelacion) => {
    var consulta = solicitud.Consulta?.Trim();
    if (string.IsNullOrWhiteSpace(consulta) || consulta.Length > 2000)
        return Results.BadRequest(new { mensaje = "Escribe una consulta de entre 1 y 2000 caracteres." });
    var clave = configuracion["DeepSeek:ClaveApi"];
    if (string.IsNullOrWhiteSpace(clave)) return Results.Json(new { mensaje = "El asistente está pendiente de activación. Configura la clave de DeepSeek en el servidor." }, statusCode: 503);
    using var peticion = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
    peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clave);
    // El contrato de DeepSeek exige conservar estos nombres de propiedades.
    peticion.Content = JsonContent.Create(new {
        model = configuracion["DeepSeek:Modelo"] ?? "deepseek-flash",
        messages = new[] {
            new { role = "system", content = "Eres el asistente de Taller Ríos, un taller de soldadura industrial y reparación de semirremolques. Responde en español de forma clara y breve. Ayuda a redactar descripciones de trabajos, organizar órdenes y explicar procesos. No tienes acceso a su base de datos. No inventes clientes, precios, existencias ni estados de órdenes. No ejecutes acciones. Para costos, solicita los valores acordados. Las reparaciones requieren evaluación técnica presencial." },
            new { role = "user", content = consulta }
        },
        max_tokens = 1024, reasoning_effort = "none", stream = false
    });
    try {
        using var respuesta = await fabrica.CreateClient("DeepSeek").SendAsync(peticion, cancelacion);
        if (!respuesta.IsSuccessStatusCode) {
            registro.LogWarning("DeepSeek devolvió el estado {Estado}.", (int)respuesta.StatusCode);
            var mensaje = respuesta.StatusCode switch {
                HttpStatusCode.Unauthorized => "La clave de DeepSeek no fue aceptada. Revisa la configuración del servidor.",
                HttpStatusCode.PaymentRequired => "La cuenta de DeepSeek necesita saldo para responder.",
                HttpStatusCode.TooManyRequests => "DeepSeek está ocupado. Intenta de nuevo en un momento.",
                _ => "No se pudo obtener una respuesta del asistente. Intenta más tarde."
            };
            return Results.Json(new { mensaje }, statusCode: 502);
        }
        using var documento = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(cancelacion), cancellationToken: cancelacion);
        var texto = documento.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(texto)) return Results.Json(new { mensaje = "El asistente no devolvió una respuesta. Intenta de nuevo." }, statusCode: 502);
        return Results.Ok(new { respuesta = texto });
    }
    catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested) { return Results.Json(new { mensaje = "El asistente tardó demasiado. Intenta de nuevo." }, statusCode: 504); }
    catch (Exception excepcion) when (excepcion is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException) {
        registro.LogWarning("No fue posible recibir una respuesta válida. Tipo: {Tipo}.", excepcion.GetType().Name);
        return Results.Json(new { mensaje = "No se pudo conectar con el asistente. Intenta más tarde." }, statusCode: 502);
    }
}).RequireRateLimiting("consultas");
aplicacion.Run();
