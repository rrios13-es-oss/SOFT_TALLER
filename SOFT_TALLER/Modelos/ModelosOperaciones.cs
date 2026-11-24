using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace SOFT_TALLER.Modelos;

[Table("MovimientoInsumo")]
public class MovimientoInsumo {
    [Key,Column("ID_MovimientoInsumo")] public int Identificador {get;set;}
    [Column("Stock_ID_Stock")] public int IdentificadorExistencia {get;set;}
    public Existencia? Existencia {get;set;}
    [Column("OrdenDeTrab_ID_OrdenDeTrab")] public int? IdentificadorOrden {get;set;}
    public OrdenTrabajo? Orden {get;set;}
    [Column("DetalleComp_ID_DetalleComp")] public int? IdentificadorDetalleCompra {get;set;}
    public DetalleCompra? DetalleCompra {get;set;}
    [Column("Usuario_ID_Usuario")] public int IdentificadorUsuario {get;set;}
    public UsuarioSistema? Usuario {get;set;}
    [MaxLength(30)] public string Tipo {get;set;}="";
    [Precision(20,2)] public decimal Cantidad {get;set;}
    [Precision(18,2)] public decimal PrecioCosto {get;set;}
    public DateTime Fecha {get;set;}
    [MaxLength(250)] public string Motivo {get;set;}="";
    public Guid CodigoOperacion {get;set;}
    [Column("MovimientoOrigen_ID")] public int? IdentificadorReversion {get;set;}
}
[Table("CobroOrden")]
public class CobroOrden {
    [Key,Column("ID_CobroOrden")] public int Identificador {get;set;}
    [Column("OrdenDeTrab_ID_OrdenDeTrab")] public int IdentificadorOrden {get;set;}
    public OrdenTrabajo? Orden {get;set;}
    [Column("Usuario_ID_Usuario")] public int IdentificadorUsuario {get;set;}
    public UsuarioSistema? Usuario {get;set;}
    [Precision(10,2)] public decimal Importe {get;set;}
    [MaxLength(30)] public string Medio {get;set;}="Efectivo";
    [MaxLength(100)] public string Referencia {get;set;}="";
    public DateTime Fecha {get;set;}
    public bool Anulado {get;set;}
    [MaxLength(250)] public string? MotivoAnulacion {get;set;}
    public Guid CodigoOperacion {get;set;}
}
public class SolicitudOrden {
    public int Cliente {get;set;}
    public int? Remolque {get;set;}
    public int? Semirremolque {get;set;}
    public int? Trabajador {get;set;}
    public string Observaciones {get;set;}="";
    public Guid CodigoOperacion {get;set;}=Guid.NewGuid();
}
public class FichaOrden {
    public required OrdenTrabajo Orden {get;set;}
    public List<DetalleOrden> Servicios {get;set;}=[];
    public List<MovimientoInsumo> Movimientos {get;set;}=[];
    public List<CobroOrden> Cobros {get;set;}=[];
    public List<Servicio> CatalogoServicios {get;set;}=[];
    public List<Existencia> Existencias {get;set;}=[];
    public List<EntradaBitacora> Historial {get;set;}=[];
    public bool PuedeEditar {get;set;}
    public bool PuedeCobrar {get;set;}
    public bool PuedeConsumir {get;set;}
    public bool PuedeAnular {get;set;}
    public decimal Cobrado=>Cobros.Where(c=>!c.Anulado).Sum(c=>c.Importe);
    public decimal Pendiente=>Orden.Total-Cobrado;
}
public class FormularioOrden {
    public SolicitudOrden Datos {get;set;}=new();
    public List<Cliente> Clientes {get;set;}=[];
    public List<Remolque> Remolques {get;set;}=[];
    public List<Semirremolque> Semirremolques {get;set;}=[];
    public List<Trabajador> Personal {get;set;}=[];
}
public class FichaInsumo {
    public required Insumo Insumo {get;set;}
    public List<Existencia> Existencias {get;set;}=[];
    public List<Almacen> Almacenes {get;set;}=[];
    public List<MovimientoInsumo> Movimientos {get;set;}=[];
    public bool PuedeEditar {get;set;}
}
public class FichaCompra {
    public required Compra Compra {get;set;}
    public List<DetalleCompra> Detalles {get;set;}=[];
    public List<Insumo> Insumos {get;set;}=[];
    public List<Almacen> Almacenes {get;set;}=[];
    public bool PuedeEditar {get;set;}
    public bool PuedeAnular {get;set;}
}
public class FiltroReporte {
    public DateTime? Desde {get;set;}
    public DateTime? Hasta {get;set;}
    public int? Usuario {get;set;}
}
public record ImporteMes(string Mes,decimal Ingresos,decimal Egresos);
public class IndicadoresTaller {
    public FiltroReporte Filtro {get;set;}=new();
    public List<OpcionRegistro> Usuarios {get;set;}=[];
    public List<OrdenTrabajo> Ordenes {get;set;}=[];
    public List<CobroOrden> Cobros {get;set;}=[];
    public List<Compra> Compras {get;set;}=[];
    public int EnEspera {get;set;}
    public int Activas {get;set;}
    public int Terminadas {get;set;}
    public int UsuariosActivos {get;set;}
    public int TotalOrdenes {get;set;}
    public decimal Ingresos {get;set;}
    public decimal Egresos {get;set;}
    public decimal Pendiente {get;set;}
    public decimal Neto=>Ingresos-Egresos;
    public List<ImporteMes> Meses {get;set;}=[];
}
public class FilaPermiso {
    public string Funcion {get;set;}="";
    public string Titulo {get;set;}="";
    public bool Mostrar {get;set;}
    public bool Guardar {get;set;}
    public bool Modificar {get;set;}
    public bool Eliminar {get;set;}
}
public class MatrizPermisos {
    public int Rol {get;set;}
    public string NombreRol {get;set;}="";
    public List<FilaPermiso> Filas {get;set;}=[];
}
public class ErrorOperacion(string mensaje):Exception(mensaje);
