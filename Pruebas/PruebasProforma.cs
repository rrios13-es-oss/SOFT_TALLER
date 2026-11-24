using System.Security.Cryptography;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;
using SOFT_TALLER.Servicios;
using SOFT_TALLER.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

public static class PruebasProforma {
    private static void Comprobar(bool cumple,string mensaje){if(!cumple)throw new Exception(mensaje);Console.WriteLine("Proforma correcta: "+mensaje);}
    public static async Task Ejecutar(ContextoTaller db,ServicioOperaciones operaciones,int actor,Cliente cliente,Servicio s1,Servicio s2) {
        var documento=await db.Proformas.AsNoTracking().SingleAsync();
        var datos=ServicioProformas.Leer(documento);
        Comprobar(datos.Total==352&&datos.Abonos==152.5m&&datos.Saldo==199.5m,"captura automática al cierre antes de la anulación posterior del abono");
        Comprobar(Convert.ToHexString(SHA256.HashData(documento.ArchivoExcel))==documento.HuellaExcel,"integridad del archivo almacenado");
        var controlador=new ProformasController(db,operaciones,new ServicioProformas(db,new GeneradorExcelProforma())){ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"2")],"Pruebas"))}}};
        try{await controlador.Excel(documento.IdentificadorOrden);throw new Exception("Un usuario sin consulta de cobros descargó el documento.");}catch(UnauthorizedAccessException){Console.WriteLine("Proforma correcta: controlador rechaza descarga sin permiso económico.");}
        await operaciones.EstadoOrdenAsync(documento.IdentificadorOrden,"Terminada",actor);
        Comprobar(await db.Proformas.CountAsync()==1,"cierre repetido no duplica ni sustituye la proforma");
        var cuenta=await db.Usuarios.Include(u=>u.Taller).SingleAsync(u=>u.Identificador==actor);
        cuenta.Taller!.Nombre="Taller modificado";var c=await db.Clientes.SingleAsync(c=>c.Identificador==cliente.Identificador);c.Nombre="Cliente modificado";
        await db.SaveChangesAsync();
        var conservado=await db.Proformas.AsNoTracking().SingleAsync();
        Comprobar(conservado.DatosJson==documento.DatosJson&&conservado.ArchivoExcel.SequenceEqual(documento.ArchivoExcel),"datos y bytes conservados después de cambiar catálogos, cliente y taller");
        var nueva=await operaciones.CrearOrdenAsync(new SolicitudOrden{Cliente=cliente.Identificador},actor);
        await operaciones.EstadoOrdenAsync(nueva,"Activa",actor);await operaciones.AgregarServicioAsync(nueva,s1.Identificador,1,12.75m,Guid.NewGuid(),actor);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RechazarProforma BEFORE INSERT ON ProformaOrden BEGIN SELECT RAISE(ABORT, 'Fallo simulado al guardar proforma'); END;");
        try {await operaciones.EstadoOrdenAsync(nueva,"Terminada",actor);throw new Exception("Se esperaba fallo del guardado");}catch(DbUpdateException){}
        var fallida=await db.Ordenes.AsNoTracking().SingleAsync(o=>o.Identificador==nueva);
        Comprobar(fallida.Estado=="Activa"&&fallida.FechaFinalizacion is null&&!await db.Proformas.AnyAsync(p=>p.IdentificadorOrden==nueva),"rollback completo de cierre cuando falla el archivo");
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RechazarProforma;");await operaciones.EstadoOrdenAsync(nueva,"Terminada",actor);
        Comprobar(await db.Proformas.AnyAsync(p=>p.IdentificadorOrden==nueva),"reintento posterior guarda el cierre y la proforma");
        var ejemplo=new DatosProforma{Orden=999,FechaEmision=ServicioOperaciones.Ahora,FechaFinalizacion=ServicioOperaciones.Ahora,Taller="TALLER RIOS · EJEMPLO",Nit="00000000",Direccion="Dirección de ejemplo",TelefonoTaller="00000000",Cliente="Cliente de ejemplo",DocumentoCliente="00000000",TelefonoCliente="00000000",Remolque="0000-ABC",Semirremolque="SEMI-001",Responsable="Personal de ejemplo",Observaciones="Documento de prueba. Sin operaciones reales. Los importes muestran el diseño aprobado.",Total=640,Abonos=500,Servicios=[new(){Nombre="Soldadura de puntos",Descripcion="Reparación localizada de la unidad.",Cantidad=2,Precio=150,Subtotal=300},new(){Nombre="Refuerzo de soporte",Descripcion="Montaje y soldadura del refuerzo.",Cantidad=1,Precio=220,Subtotal=220},new(){Nombre="Alineación y ajuste",Descripcion="Verificación final de la estructura.",Cantidad=1,Precio=120,Subtotal=120}]};
        var generador=new GeneradorExcelProforma();var bytes=generador.Generar(ejemplo,generador.Logo());
        using(var libro=new XLWorkbook(new MemoryStream(bytes))){var hoja=libro.Worksheet(1);Comprobar(hoja.Cell("U23").GetValue<decimal>()==640&&hoja.Cell("U28").GetValue<decimal>()==500&&hoja.Cell("U33").GetValue<decimal>()==140,"Excel calculado con importes numéricos y saldo correcto");Comprobar((int)hoja.PageSetup.PaperSize==66&&hoja.Pictures.Count()==1,"papel A2 y logo incorporados");Comprobar(hoja.Cell("Q21").GetValue<decimal>()==300,"fórmula cantidad por precio en Excel");}
        if(Environment.GetEnvironmentVariable("EXPORTAR_MUESTRA_PROFORMA")=="1"){
            var salidas=Path.GetFullPath("outputs/Proformas_integradas_2026-11-24");Directory.CreateDirectory(salidas);await File.WriteAllBytesAsync(Path.Combine(salidas,"Proforma_ejemplo.xlsx"),bytes);
        }
        var largo=new string('A',250);ejemplo.Servicios=Enumerable.Range(1,11).Select(i=>new LineaProforma{Nombre="Servicio "+i,Descripcion=largo,Cantidad=1,Precio=10,Subtotal=10}).ToList();ejemplo.Total=110;ejemplo.Abonos=20;
        var extenso=generador.Generar(ejemplo,generador.Logo());using(var libro=new XLWorkbook(new MemoryStream(extenso))){Comprobar(libro.Worksheets.Count==3&&libro.Worksheet(3).Cell("Q21").GetValue<decimal>()==10,"11 servicios en tres páginas sin perder cantidades ni precios");}
        ejemplo.Cliente="=HYPERLINK(\"https://example.invalid\",\"Prueba\")";var literal=generador.Generar(ejemplo,generador.Logo());using(var libro=new XLWorkbook(new MemoryStream(literal))){Comprobar(!libro.Worksheet(1).Cell("A11").HasFormula&&libro.Worksheet(1).Cell("A11").GetString()==ejemplo.Cliente,"texto del cliente no se ejecuta como fórmula");}
        // Registro visual de ejemplo solamente en la base SQLite del proceso de pruebas.
        ejemplo.Servicios=ServicioProformas.Leer(documento).Servicios;
        Console.WriteLine("PRUEBAS DE PROFORMAS COMPLETADAS. Ninguna escritura de prueba ocurrió en SQL Server.");
    }
}
