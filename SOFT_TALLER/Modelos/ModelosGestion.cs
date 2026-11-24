namespace SOFT_TALLER.Modelos;
public record DefinicionCampo(string Propiedad,string Etiqueta,bool Obligatorio,int Longitud,int Precision,int Escala,string? Referencia,bool Automatico);
public record DefinicionTabla(string Ruta,string Titulo,string TablaSql,string Modulo,Type Tipo,IReadOnlyList<DefinicionCampo> Campos,bool Editable);
public record DefinicionModulo(string Ruta,string Titulo,string Descripcion,string Icono);
public record OpcionRegistro(int Identificador,string Texto);
public class ModeloConsultaGestion {
    public required DefinicionTabla Tabla {get;set;}
    public List<string[]> Filas {get;set;}=[];
    public bool PuedeEditar {get;set;}
    public bool PuedeRegistrar {get;set;}
    public bool HayMas {get;set;}
}
public class ModeloFormularioGestion {
    public string? Regresar {get;set;}
    public required DefinicionTabla Tabla {get;set;}
    public int Identificador {get;set;}
    public Dictionary<string,string> Valores {get;set;}=[];
    public Dictionary<string,List<OpcionRegistro>> Opciones {get;set;}=[];
}
public class ModeloAcceso {
    public string Usuario {get;set;}="";
    public string Clave {get;set;}="";
    public string Correo {get;set;}="";
    public string NombreTaller {get;set;}="Taller Ríos";
    public string DocumentoTributario {get;set;}="";
    public string Direccion {get;set;}="";
    public string Telefono {get;set;}="";
}
