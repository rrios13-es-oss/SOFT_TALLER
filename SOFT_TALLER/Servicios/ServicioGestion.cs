using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;

namespace SOFT_TALLER.Servicios;
public class ServicioGestion(ContextoTaller contexto) {
    public int? UltimoIdentificadorGuardado {get;private set;}
    private async Task<List<object[]>> ConsultarTipado<T>(DefinicionTabla tabla) where T:class {
        var parametro=Expression.Parameter(typeof(T),"registro");
        var campos=new[]{"Identificador"}.Concat(tabla.Campos.Select(campo=>campo.Propiedad));
        var vector=Expression.NewArrayInit(typeof(object),campos.Select(campo=>Expression.Convert(Expression.Property(parametro,campo),typeof(object))));
        var seleccion=Expression.Lambda<Func<T,object[]>>(vector,parametro);
        // Solo se seleccionan los campos visibles: ClaveCifrada queda fuera del SQL del listado.
        return await contexto.Set<T>().AsNoTracking().OrderBy(registro=>EF.Property<int>(registro,"Identificador")).Select(seleccion).Take(201).ToListAsync();
    }
    public async Task<List<object[]>> ConsultarAsync(DefinicionTabla tabla) {
        var metodo=GetType().GetMethod(nameof(ConsultarTipado),BindingFlags.Instance|BindingFlags.NonPublic)!.MakeGenericMethod(tabla.Tipo);
        return await (Task<List<object[]>>)metodo.Invoke(this,[tabla])!;
    }
    public static string Formatear(object? valor) => valor switch {
        null=>"—", bool permiso=>permiso?"Sí":"No",DateTime fecha=>fecha.ToString("dd/MM/yyyy HH:mm"),decimal numero=>numero.ToString("0.##"),_=>valor.ToString()??""
    };
    public async Task<ModeloFormularioGestion> FormularioAsync(DefinicionTabla tabla,int identificador) {
        var modelo=new ModeloFormularioGestion{Tabla=tabla,Identificador=identificador};
        if(identificador>0) {
            var registro=await contexto.FindAsync(tabla.Tipo,identificador)??throw new KeyNotFoundException();
            foreach(var campo in tabla.Campos) {
                var valor=tabla.Tipo.GetProperty(campo.Propiedad)!.GetValue(registro);
                modelo.Valores[campo.Propiedad]=valor switch {DateTime fecha=>fecha.ToString("yyyy-MM-ddTHH:mm"),decimal numero=>numero.ToString(CultureInfo.InvariantCulture),bool permiso=>permiso?"true":"false",_=>valor?.ToString()??""};
            }
        }
        foreach(var campo in tabla.Campos.Where(campo=>campo.Referencia is not null)) {
            var referencia=CatalogoGestion.Buscar(campo.Referencia!)!;
            var filas=await ConsultarAsync(referencia);
            var indiceNombre=referencia.Campos.ToList().FindIndex(campo=>campo.Propiedad is "Nombre" or "Placa" or "Codigo");
            modelo.Opciones[campo.Propiedad]=filas.Take(200).Select(fila=>new OpcionRegistro((int)fila[0],indiceNombre>=0?$"{fila[0]} · {fila[indiceNombre+1]}":$"{referencia.Titulo} #{fila[0]}")).ToList();
        }
        return modelo;
    }
    public async Task<bool> PuedeAsync(int usuario,DefinicionTabla tabla,bool editar,bool nuevo=false) {
        var acceso=await contexto.Usuarios.AsNoTracking().Where(registro=>registro.Identificador==usuario).Select(registro=>new{registro.Estado,registro.IdentificadorRol}).SingleOrDefaultAsync();
        if(acceso is null || !acceso.Estado.Trim().Equals("Activo",StringComparison.OrdinalIgnoreCase)) return false;
        var nombreRol=await contexto.Roles.Where(rol=>rol.Identificador==acceso.IdentificadorRol).Select(rol=>rol.Nombre).SingleAsync();
        if(nombreRol.Trim().Equals("Administrador",StringComparison.OrdinalIgnoreCase)) return true;
        if(editar&&new[]{"usuarios","roles","funciones","permisos"}.Contains(tabla.Ruta)) return false;
        return await (from permiso in contexto.Permisos join funcion in contexto.Funciones on permiso.IdentificadorFuncion equals funcion.Identificador where permiso.IdentificadorRol==acceso.IdentificadorRol && funcion.Nombre==tabla.TablaSql && (editar?(nuevo?permiso.Guardar:permiso.Modificar):permiso.Mostrar) select permiso.Identificador).AnyAsync();
    }
    public async Task<List<string>> GuardarAsync(DefinicionTabla tabla,int identificador,Dictionary<string,string> valores,string? clave,int responsable) {
        var errores=new List<string>();
        if(new[]{"ordenes","detalles-ordenes","compras","detalles-compras","existencias"}.Contains(tabla.Ruta)) return ["Utiliza la ficha de la orden, compra o insumo para esta operación."];
        if(!tabla.Editable || !await PuedeAsync(responsable,tabla,true,identificador==0)) return ["No tienes permiso para guardar estos datos."];
        await using var transaccion=await contexto.Database.BeginTransactionAsync();
        var registro=identificador==0?Activator.CreateInstance(tabla.Tipo)!:await contexto.FindAsync(tabla.Tipo,identificador);
        if(registro is null) return ["El registro ya no está disponible."];
        var compraAnterior=(registro as DetalleCompra)?.IdentificadorCompra??0;
        var ordenAnterior=(registro as DetalleOrden)?.IdentificadorOrden??0;
        foreach(var campo in tabla.Campos.Where(campo=>!campo.Automatico)) {
            var propiedad=tabla.Tipo.GetProperty(campo.Propiedad)!;
            valores.TryGetValue(campo.Propiedad,out var original);
            var texto=(original??"").Trim();
            object? valor=null;
            if(propiedad.PropertyType==typeof(bool)) valor=texto is "true" or "on";
            else if(texto.Length==0) { if(campo.Obligatorio) errores.Add($"Completa {campo.Etiqueta}."); }
            else if(propiedad.PropertyType==typeof(string)) { if(texto.Length>campo.Longitud) errores.Add($"{campo.Etiqueta} admite como máximo {campo.Longitud} caracteres."); if(campo.Propiedad=="Correo"&&!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(texto)) errores.Add("Escribe un correo válido."); valor=texto; }
            else if(propiedad.PropertyType==typeof(int)) { if(!int.TryParse(texto,out var entero)||entero<=0) errores.Add($"Selecciona un valor válido para {campo.Etiqueta}."); else valor=entero; }
            else if(propiedad.PropertyType==typeof(DateTime)) { if(!DateTime.TryParse(texto,CultureInfo.InvariantCulture,DateTimeStyles.None,out var fecha)||fecha.Year<1753) errores.Add($"Revisa la fecha de {campo.Etiqueta}."); else valor=fecha; }
            else if(propiedad.PropertyType==typeof(decimal)) {
                if(!decimal.TryParse(texto,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var numero)||numero<0||decimal.Round(numero,campo.Escala)!=numero||numero>=Limite(campo.Precision-campo.Escala)) errores.Add($"Revisa el número de {campo.Etiqueta}; admite {campo.Escala} decimales.");
                else if(campo.Propiedad=="Cantidad"&&numero<=0) errores.Add("La cantidad debe ser mayor que cero.");
                else valor=numero;
            }
            if(valor is not null && campo.Referencia is not null && await contexto.FindAsync(CatalogoGestion.Buscar(campo.Referencia)!.Tipo,valor) is null) errores.Add($"La referencia de {campo.Etiqueta} no existe.");
            if(valor is not null || !campo.Obligatorio) propiedad.SetValue(registro,valor);
        }
        if(registro is FuncionSistema funcion&&await contexto.Funciones.AnyAsync(f=>f.Nombre==funcion.Nombre&&f.Identificador!=identificador))errores.Add("Ya existe esa función del sistema.");
        if(registro is CategoriaServicio categoria&&!new[]{"Activa","Inactiva","Activo","Inactivo"}.Contains(categoria.Estado))errores.Add("Selecciona un estado válido para la categoría.");
        if(registro is UsuarioSistema usuario) {
            if(!new[]{"Activo","Inactivo"}.Contains(usuario.Estado)) errores.Add("Selecciona Activo o Inactivo para el usuario.");
            if(identificador==0&&string.IsNullOrEmpty(clave)) errores.Add("Escribe una contraseña para el usuario nuevo.");
            if(!string.IsNullOrEmpty(clave)) { if(clave.Length<8||clave.Length>128) errores.Add("La contraseña debe tener entre 8 y 128 caracteres."); else usuario.ClaveCifrada=new PasswordHasher<UsuarioSistema>().HashPassword(usuario,clave); }
            if(await contexto.Usuarios.AnyAsync(otro=>otro.Nombre==usuario.Nombre&&otro.Identificador!=identificador)) errores.Add("Ya existe un usuario con ese nombre.");
            if(identificador==responsable && (usuario.Estado!="Activo"||!await contexto.Roles.AnyAsync(rol=>rol.Identificador==usuario.IdentificadorRol&&rol.Nombre=="Administrador"))) errores.Add("Conserva activo tu propio acceso de administrador.");
        }
        if(registro is Existencia existencia&&await contexto.Existencias.AnyAsync(otra=>otra.Identificador!=identificador&&otra.IdentificadorAlmacen==existencia.IdentificadorAlmacen&&otra.IdentificadorInsumo==existencia.IdentificadorInsumo)) errores.Add("Ese material ya tiene existencias en el almacén. Edita el registro existente.");
        if(registro is PermisoRol permiso&&await contexto.Permisos.AnyAsync(otro=>otro.Identificador!=identificador&&otro.IdentificadorRol==permiso.IdentificadorRol&&otro.IdentificadorFuncion==permiso.IdentificadorFuncion)) errores.Add("Ya hay permisos para ese rol y función.");
        if(registro is RolUsuario rolEditado && identificador>0 && await contexto.Usuarios.AnyAsync(usuario=>usuario.Identificador==responsable&&usuario.IdentificadorRol==identificador) && !rolEditado.Nombre.Trim().Equals("Administrador",StringComparison.OrdinalIgnoreCase)) errores.Add("Conserva el nombre del rol que administra tu propio acceso.");
        if(errores.Count>0) return errores;
        var fechaLocal=DateTime.UtcNow.AddHours(-4);
        if(registro is Existencia stock) stock.FechaActualizacion=fechaLocal;
        if(registro is DetalleCompra detalle) detalle.Subtotal=decimal.Round(detalle.Cantidad*detalle.PrecioUnitario,2);
        if(identificador==0) contexto.Add(registro);
        try {
            await contexto.SaveChangesAsync();
            UltimoIdentificadorGuardado=(int)tabla.Tipo.GetProperty("Identificador")!.GetValue(registro)!;
            if(registro is DetalleCompra compra) {
                foreach(var codigoCompra in new[]{compraAnterior,compra.IdentificadorCompra}.Where(codigo=>codigo>0).Distinct()) {
                    var total=await contexto.DetallesCompras.Where(detalle=>detalle.IdentificadorCompra==codigoCompra).SumAsync(detalle=>(decimal?)detalle.Subtotal)??0;
                    var cabecera=await contexto.Compras.FindAsync(codigoCompra); cabecera!.Total=total;
                }
            }
            if(registro is DetalleOrden orden) {
                foreach(var codigoOrden in new[]{ordenAnterior,orden.IdentificadorOrden}.Where(codigo=>codigo>0).Distinct()) {
                    var total=await contexto.DetallesOrdenes.Where(detalle=>detalle.IdentificadorOrden==codigoOrden).SumAsync(detalle=>(decimal?)detalle.Subtotal)??0;
                    var cabecera=await contexto.Ordenes.FindAsync(codigoOrden); cabecera!.Total=total;
                }
            }
            var codigo=(int)tabla.Tipo.GetProperty("Identificador")!.GetValue(registro)!;
            contexto.Bitacora.Add(new EntradaBitacora{Descripcion=$"{tabla.Titulo}: registro #{codigo} {(identificador==0?"creado":"editado")}",Accion=identificador==0?"Registrar":"Editar",Fecha=fechaLocal,Hora=fechaLocal,IdentificadorUsuario=responsable});
            await contexto.SaveChangesAsync(); await transaccion.CommitAsync();
        } catch(DbUpdateException) { return ["No se pudo guardar. Revisa los valores y las relaciones del registro."]; }
        return [];
    }
    private static decimal Limite(int digitos) { if(digitos>=29)return decimal.MaxValue; decimal limite=1;for(var indice=0;indice<digitos;indice++)limite*=10;return limite; }
}
