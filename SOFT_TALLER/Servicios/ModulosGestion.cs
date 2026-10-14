using SOFT_TALLER.Modelos;
namespace SOFT_TALLER.Servicios;
public static class ModulosGestion {
    private static readonly string[] OrdenTablas=["talleres","usuarios","roles","funciones","permisos","personal","bitacora","clientes","remolques","semirremolques","ordenes","detalles-ordenes","servicios","categorias","insumos","almacenes","existencias","compras","detalles-compras"];
    public static IEnumerable<DefinicionTabla> TablasDelModulo(string ruta)=>CatalogoGestion.Tablas.Where(tabla=>tabla.Modulo==ruta).OrderBy(tabla=>Array.IndexOf(OrdenTablas,tabla.Ruta));
    public static readonly IReadOnlyList<DefinicionModulo> Modulos = [
        new("administracion","Administración","Taller, usuarios, roles, permisos, personal y bitácora.","personas"),
        new("clientes-unidades","Clientes y unidades","Clientes, remolques y semirremolques del taller.","chata"),
        new("ordenes-servicios","Órdenes y servicios","Órdenes, detalle de trabajos, servicios y categorías.","herramienta"),
        new("inventario-compras","Inventario y compras","Insumos, almacenes, existencias y compras.","caja"),
        new("reportes","Reportes","Indicadores y consultas de la gestión integral.","grafico")
    ];
}
