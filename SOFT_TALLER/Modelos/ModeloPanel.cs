namespace SOFT_TALLER.Modelos;

public class ModeloPanel {
    public bool ConexionDisponible { get; set; }
    public int TotalOrdenes { get; set; }
    public int OrdenesActivas { get; set; }
    public int TotalClientes { get; set; }
    public int MaterialesBajos { get; set; }
    public int Personal { get; set; }
    public int Servicios { get; set; }
    public decimal ComprasMes { get; set; }
    public DateTimeOffset Actualizado { get; set; } = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-4));
    public List<ResumenOrden> OrdenesRecientes { get; set; } = [];
    public List<ResumenExistencia> AlertasMateriales { get; set; } = [];
    public List<ResumenEstado> Estados { get; set; } = [];
    public List<ResumenMes> ComprasMensuales { get; set; } = [];
    public static string EstadoNormalizado(string? estado) => string.IsNullOrWhiteSpace(estado) ? "Sin estado" : estado.Trim();
    public static bool EsOrdenActiva(string estado) => !new[] { "finalizada", "finalizado", "terminada", "terminado", "completada", "completado", "entregada", "entregado", "cerrada", "cerrado", "cancelada", "cancelado", "anulada", "anulado" }.Contains(EstadoNormalizado(estado).ToLowerInvariant());
}
public record ResumenOrden(int Identificador, string Cliente, DateTime Fecha, string Estado, decimal Total);
public record ResumenExistencia(string Insumo, string Almacen, decimal Cantidad, decimal Minimo);
public record ResumenEstado(string Estado, int Cantidad);
public record ResumenMes(string Mes, decimal Total);
public class ModeloListado {
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string[] Columnas { get; set; } = [];
    public List<string[]> Filas { get; set; } = [];
    public bool ConexionDisponible { get; set; } = true;
    public bool LimiteAlcanzado { get; set; }
}
public class ModeloError {
    public string? IdentificadorSolicitud { get; set; }
}
