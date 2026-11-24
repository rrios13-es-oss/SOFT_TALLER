using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace SOFT_TALLER.Modelos;

[Table("Almacen")] public class Almacen {
    [Key, Column("ID_Almacen")] public int Identificador { get; set; }
    [Column("Ubicacion"), MaxLength(50)] public string Ubicacion { get; set; } = "";
    [Column("Taller_ID_Taller")] public int IdentificadorTaller { get; set; }
    public Taller? Taller { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
}

[Table("Bitacora")] public class EntradaBitacora {
    [Key, Column("ID_Bitacora")] public int Identificador { get; set; }
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
    [Column("Accion"), MaxLength(20)] public string Accion { get; set; } = "";
    [Column("Fecha", TypeName="datetime")] public DateTime Fecha { get; set; }
    [Column("Hora", TypeName="datetime")] public DateTime Hora { get; set; }
    [Column("Usuario_ID_Usuario")] public int IdentificadorUsuario { get; set; }
    public UsuarioSistema? Usuario { get; set; }
}

[Table("Categoria")] public class CategoriaServicio {
    [Key, Column("ID_Categoria")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(50)] public string Nombre { get; set; } = "";
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
    [Column("Estado"), MaxLength(30)] public string Estado { get; set; } = "";
}

[Table("Cliente")] public class Cliente {
    [Key, Column("ID_Cliente")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
    [Column("Apellido"), MaxLength(30)] public string Apellido { get; set; } = "";
    [Column("CiNit"), Precision(10,2)] public decimal Documento { get; set; }
    [Column("Telefono"), Precision(10,2)] public decimal Telefono { get; set; }
    [Column("Correo"), MaxLength(30)] public string? Correo { get; set; }
}

[Table("Compra")] public class Compra {
    [Column("Tipo"),MaxLength(20)] public string Tipo {get;set;}="Compra";
    [Column("UsuarioRegistro_ID_Usuario")] public int? IdentificadorUsuarioRegistro {get;set;}
    public UsuarioSistema? UsuarioRegistro {get;set;}
    [Column("FechaPago")] public DateTime? FechaPago {get;set;}
    [Column("CodigoOperacion")] public Guid CodigoOperacion {get;set;}=Guid.NewGuid();
    [Column("MotivoAnulacion"),MaxLength(250)] public string? MotivoAnulacion {get;set;}
    [Key, Column("ID_Compra")] public int Identificador { get; set; }
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
    [Column("FechaCmp", TypeName="datetime")] public DateTime Fecha { get; set; }
    [Column("Estado"), MaxLength(50)] public string Estado { get; set; } = "";
    [Column("TotalCmp"), Precision(10,2)] public decimal Total { get; set; }
    [Column("NotIng"), Precision(10,0)] public decimal NumeroIngreso { get; set; }
}

[Table("DetalleComp")] public class DetalleCompra {
    [Column("Almacen_ID_Almacen")] public int? IdentificadorAlmacen {get;set;}
    public Almacen? Almacen {get;set;}
    [Column("Concepto"),MaxLength(250)] public string Concepto {get;set;}="";
    [Column("CodigoOperacion")] public Guid CodigoOperacion {get;set;}=Guid.NewGuid();
    [Column("Anulado")] public bool Anulado {get;set;}
    [Key, Column("ID_DetalleComp")] public int Identificador { get; set; }
    [Column("Cantidad"), Precision(10,2)] public decimal Cantidad { get; set; }
    [Column("PrecioUnt"), Precision(10,2)] public decimal PrecioUnitario { get; set; }
    [Column("Subtotal"), Precision(10,2)] public decimal Subtotal { get; set; }
    [Column("Insumo_ID_Insumo")] public int? IdentificadorInsumo { get; set; }
    public Insumo? Insumo { get; set; }
    [Column("Compra_ID_Compra")] public int IdentificadorCompra { get; set; }
    public Compra? Compra { get; set; }
}

[Table("DetalleOrd")] public class DetalleOrden {
    [Column("PrecioPactado"),Precision(18,2)] public decimal PrecioPactado {get;set;}
    [Column("CodigoOperacion")] public Guid CodigoOperacion {get;set;}=Guid.NewGuid();
    [Column("Anulado")] public bool Anulado {get;set;}
    [Key, Column("ID_DetalleOrd")] public int Identificador { get; set; }
    [Column("Cantidad"), Precision(20,0)] public decimal Cantidad { get; set; }
    [Column("Subtotal"), Precision(30,2)] public decimal Subtotal { get; set; }
    [Column("OrdenDeTrab_ID_OrdenDeTrab")] public int IdentificadorOrden { get; set; }
    public OrdenTrabajo? Orden { get; set; }
    [Column("Servicio_ID_Servicio")] public int IdentificadorServicio { get; set; }
    public Servicio? Servicio { get; set; }
}

[Table("Funcion")] public class FuncionSistema {
    [Key, Column("ID_Funcion")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
}

[Table("Insumo")] public class Insumo {
    [Column("UnidadMedida"),MaxLength(20)] public string UnidadMedida {get;set;}="Unidad";
    [Key, Column("ID_Insumo")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(30)] public string Nombre { get; set; } = "";
    [Column("Tipo"), MaxLength(250)] public string? Tipo { get; set; }
    [Column("Unidad"), Precision(10,0)] public decimal Unidad { get; set; }
    [Column("PrecioUnt"), Precision(10,2)] public decimal PrecioUnitario { get; set; }
}

[Table("OrdenDeTrab")] public class OrdenTrabajo {
    [Column("Remolque_ID_Remolque")] public int? IdentificadorRemolque {get;set;}
    public Remolque? Remolque {get;set;}
    [Column("Semi_ID_Semi")] public int? IdentificadorSemirremolque {get;set;}
    public Semirremolque? Semirremolque {get;set;}
    [Column("UsuarioRegistro_ID_Usuario")] public int? IdentificadorUsuarioRegistro {get;set;}
    public UsuarioSistema? UsuarioRegistro {get;set;}
    [Column("Observaciones"),MaxLength(1000)] public string Observaciones {get;set;}="";
    [Column("FechaFinalizacion")] public DateTime? FechaFinalizacion {get;set;}
    [Column("CodigoOperacion")] public Guid CodigoOperacion {get;set;}=Guid.NewGuid();
    [Key, Column("ID_OrdenDeTrab")] public int Identificador { get; set; }
    [Column("Estado"), MaxLength(250)] public string Estado { get; set; } = "";
    [Column("Fecha", TypeName="datetime")] public DateTime Fecha { get; set; }
    [Column("Total"), Precision(10,2)] public decimal Total { get; set; }
    [Column("Trabajador_ID_Trabajador")] public int? IdentificadorTrabajador { get; set; }
    public Trabajador? Trabajador { get; set; }
    [Column("Insumo_ID_Insumo")] public int? IdentificadorInsumo { get; set; }
    public Insumo? Insumo { get; set; }
    [Column("Cliente_ID_Cliente")] public int IdentificadorCliente { get; set; }
    public Cliente? Cliente { get; set; }
}

[Table("Remolque")] public class Remolque {
    [Key, Column("ID_Remolque")] public int Identificador { get; set; }
    [Column("Placa"), MaxLength(10)] public string Placa { get; set; } = "";
    [Column("Marca"), MaxLength(20)] public string Marca { get; set; } = "";
    [Column("Color"), MaxLength(20)] public string Color { get; set; } = "";
    [Column("Cliente_ID_Cliente")] public int IdentificadorCliente { get; set; }
    public Cliente? Cliente { get; set; }
}

[Table("Rol")] public class RolUsuario {
    [Key, Column("ID_Rol")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(50)] public string Nombre { get; set; } = "";
    [Column("Descripcion"), MaxLength(200)] public string? Descripcion { get; set; }
}

[Table("RolFunc")] public class PermisoRol {
    [Key, Column("ID_RolFunc")] public int Identificador { get; set; }
    [Column("Mostrar")] public bool Mostrar { get; set; }
    [Column("Modificar")] public bool Modificar { get; set; }
    [Column("Eliminar")] public bool Eliminar { get; set; }
    [Column("Guardar")] public bool Guardar { get; set; }
    [Column("Rol_ID_Rol")] public int IdentificadorRol { get; set; }
    public RolUsuario? Rol { get; set; }
    [Column("Funcion_ID_Funcion")] public int IdentificadorFuncion { get; set; }
    public FuncionSistema? Funcion { get; set; }
}

[Table("Semi")] public class Semirremolque {
    [Key, Column("ID_Semi")] public int Identificador { get; set; }
    [Column("Codigo"), MaxLength(30)] public string Codigo { get; set; } = "";
    [Column("CapacidadC"), Precision(10,2)] public decimal CapacidadCarga { get; set; }
    [Column("Estado"), MaxLength(30)] public string Estado { get; set; } = "";
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
    [Column("Remolque_ID_Remolque")] public int IdentificadorRemolque { get; set; }
    public Remolque? Remolque { get; set; }
}

[Table("Servicio")] public class Servicio {
    [Key, Column("ID_Servicio")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
    [Column("Descripcion"), MaxLength(250)] public string Descripcion { get; set; } = "";
    [Column("CostoBs"), Precision(31,2)] public decimal Costo { get; set; }
    [Column("Categoria_ID_Categoria")] public int IdentificadorCategoria { get; set; }
    public CategoriaServicio? Categoria { get; set; }
}

[Table("Stock")] public class Existencia {
    [Key, Column("ID_Stock")] public int Identificador { get; set; }
    [Column("CantidadAct"), Precision(20,2)] public decimal CantidadActual { get; set; }
    [Column("PrecioBs"), Precision(10,2)] public decimal Precio { get; set; }
    [Column("StockMin"), Precision(10,2)] public decimal CantidadMinima { get; set; }
    [Column("FechaUltAct", TypeName="datetime")] public DateTime FechaActualizacion { get; set; }
    [Column("Almacen_ID_Almacen")] public int IdentificadorAlmacen { get; set; }
    public Almacen? Almacen { get; set; }
    [Column("Insumo_ID_Insumo")] public int IdentificadorInsumo { get; set; }
    public Insumo? Insumo { get; set; }
}

[Table("Taller")] public class Taller {
    [Key, Column("ID_Taller")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
    [Column("NitRuc"), Precision(30,0)] public decimal DocumentoTributario { get; set; }
    [Column("Direccion"), MaxLength(100)] public string Direccion { get; set; } = "";
    [Column("Telefono"), Precision(10,0)] public decimal Telefono { get; set; }
}

[Table("Trabajador")] public class Trabajador {
    [Key, Column("ID_Trabajador")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(20)] public string Nombre { get; set; } = "";
    [Column("Especialidad"), MaxLength(30)] public string Especialidad { get; set; } = "";
    [Column("Cargo"), MaxLength(30)] public string Cargo { get; set; } = "";
    [Column("Taller_ID_Taller")] public int IdentificadorTaller { get; set; }
    public Taller? Taller { get; set; }
}

[Table("Usuario")] public class UsuarioSistema {
    [Key, Column("ID_Usuario")] public int Identificador { get; set; }
    [Column("Nombre"), MaxLength(50)] public string Nombre { get; set; } = "";
    [Column("Contraseña"), MaxLength(256)] public string ClaveCifrada { get; set; } = "";
    [Column("Correo"), MaxLength(100)] public string Correo { get; set; } = "";
    [Column("Estado"), MaxLength(50)] public string Estado { get; set; } = "";
    [Column("Taller_ID_Taller")] public int IdentificadorTaller { get; set; }
    public Taller? Taller { get; set; }
    [Column("Rol_ID_Rol")] public int IdentificadorRol { get; set; }
    public RolUsuario? Rol { get; set; }
}
