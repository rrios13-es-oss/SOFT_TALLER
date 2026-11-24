using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SOFT_TALLER.Modelos;

[Table("ProformaOrden")]
public class ProformaOrden {
    [Key,Column("ID_ProformaOrden")] public int Identificador {get;set;}
    [Column("OrdenDeTrab_ID_OrdenDeTrab")] public int IdentificadorOrden {get;set;}
    public OrdenTrabajo? Orden {get;set;}
    [Column("Usuario_ID_Usuario")] public int IdentificadorUsuario {get;set;}
    public UsuarioSistema? Usuario {get;set;}
    public DateTime FechaEmision {get;set;}
    public int VersionFormato {get;set;}=1;
    public string DatosJson {get;set;}="";
    public byte[] ArchivoExcel {get;set;}=[];
    public byte[] LogoPng {get;set;}=[];
    [MaxLength(64)] public string HuellaExcel {get;set;}="";
}

public class DatosProforma {
    public int Orden {get;set;}
    public string Numero=>$"PR-{Orden:000000}";
    public string CodigoOrden=>$"OT-{Orden:0000}";
    public DateTime FechaEmision {get;set;}
    public DateTime FechaFinalizacion {get;set;}
    public bool EmitidaPosteriormente {get;set;}
    public string Taller {get;set;}="";
    public string Nit {get;set;}="";
    public string Direccion {get;set;}="";
    public string TelefonoTaller {get;set;}="";
    public string Cliente {get;set;}="";
    public string DocumentoCliente {get;set;}="";
    public string TelefonoCliente {get;set;}="";
    public string Remolque {get;set;}="";
    public string Semirremolque {get;set;}="";
    public string Responsable {get;set;}="";
    public string Observaciones {get;set;}="";
    public string ObservacionesImpresion=>System.Text.RegularExpressions.Regex.Replace(Observaciones,@"\s+"," ").Trim();
    public List<LineaProforma> Servicios {get;set;}=[];
    public decimal Total {get;set;}
    public decimal Abonos {get;set;}
    public decimal Saldo=>Total-Abonos;
    public string NotaCobros=>"Abonos y saldo al momento de emitir este documento.";
}

public class LineaProforma {
    public string Nombre {get;set;}="";
    public string Descripcion {get;set;}="";
    public decimal Cantidad {get;set;}
    public decimal Precio {get;set;}
    public decimal Subtotal {get;set;}
}

public record VistaProforma(DatosProforma Datos,int Pagina,int TotalPaginas,List<LineaProforma> Lineas);
