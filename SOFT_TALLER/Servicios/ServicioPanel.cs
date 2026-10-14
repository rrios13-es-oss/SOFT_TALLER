using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Datos;
using SOFT_TALLER.Modelos;

namespace SOFT_TALLER.Servicios;

public class ServicioPanel(ContextoTaller contexto, ILogger<ServicioPanel> registro) {
    public async Task<ModeloPanel> ObtenerAsync(CancellationToken cancelacion) {
        var panel = new ModeloPanel();
        try {
            // DbContext no admite consultas simultáneas; estas se esperan en orden.
            var estados = await contexto.Ordenes.AsNoTracking().GroupBy(orden => orden.Estado)
                .Select(grupo => new ResumenEstado(grupo.Key, grupo.Count())).ToListAsync(cancelacion);
            panel.Estados = estados.GroupBy(estado => ModeloPanel.EstadoNormalizado(estado.Estado))
                .Select(grupo => new ResumenEstado(grupo.Key, grupo.Sum(estado => estado.Cantidad))).OrderByDescending(estado => estado.Cantidad).ToList();
            panel.TotalOrdenes = panel.Estados.Sum(estado => estado.Cantidad);
            panel.OrdenesActivas = panel.Estados.Where(estado => ModeloPanel.EsOrdenActiva(estado.Estado)).Sum(estado => estado.Cantidad);
            panel.TotalClientes = await contexto.Clientes.CountAsync(cancelacion);
            panel.Personal = await contexto.Trabajadores.CountAsync(cancelacion);
            panel.Servicios = await contexto.Servicios.CountAsync(cancelacion);
            panel.MaterialesBajos = await contexto.Existencias.CountAsync(existencia => existencia.CantidadActual <= existencia.CantidadMinima, cancelacion);
            panel.OrdenesRecientes = await (from orden in contexto.Ordenes.AsNoTracking()
                join cliente in contexto.Clientes on orden.IdentificadorCliente equals cliente.Identificador
                orderby orden.Fecha descending, orden.Identificador descending
                select new ResumenOrden(orden.Identificador, cliente.Nombre + " " + cliente.Apellido, orden.Fecha, orden.Estado, orden.Total)).Take(5).ToListAsync(cancelacion);
            panel.AlertasMateriales = await (from existencia in contexto.Existencias.AsNoTracking()
                join insumo in contexto.Insumos on existencia.IdentificadorInsumo equals insumo.Identificador
                join almacen in contexto.Almacenes on existencia.IdentificadorAlmacen equals almacen.Identificador
                where existencia.CantidadActual <= existencia.CantidadMinima
                orderby existencia.CantidadActual - existencia.CantidadMinima
                select new ResumenExistencia(insumo.Nombre, almacen.Nombre, existencia.CantidadActual, existencia.CantidadMinima)).Take(4).ToListAsync(cancelacion);
            var hoy = panel.Actualizado.Date;
            var primerMes = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-5);
            var mesSiguiente = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(1);
            var compras = await contexto.Compras.AsNoTracking().Where(compra => compra.Fecha >= primerMes && compra.Fecha < mesSiguiente)
                .Select(compra => new { compra.Fecha, compra.Total, compra.Estado }).ToListAsync(cancelacion);
            var comprasValidas = compras.Where(compra => !new[] { "cancelada", "cancelado", "anulada", "anulado" }.Contains(compra.Estado.Trim().ToLowerInvariant())).ToList();
            for (var indice = 0; indice < 6; indice++) {
                var mes = primerMes.AddMonths(indice);
                panel.ComprasMensuales.Add(new(mes.ToString("MMM yyyy"), comprasValidas.Where(compra => compra.Fecha.Year == mes.Year && compra.Fecha.Month == mes.Month).Sum(compra => compra.Total)));
            }
            panel.ComprasMes = panel.ComprasMensuales[^1].Total;
            panel.ConexionDisponible = true;
        }
        catch (Exception excepcion) when (excepcion is not OperationCanceledException) {
            registro.LogError(excepcion, "No fue posible consultar el panel del taller.");
            panel = new ModeloPanel(); // Evita presentar resultados parciales como completos.
        }
        return panel;
    }

    public async Task<ModeloListado?> ListarAsync(string modulo, CancellationToken cancelacion) {
        var listado = new ModeloListado();
        try {
            switch (modulo) {
                case "ordenes":
                    listado.Titulo = "Órdenes de trabajo"; listado.Descripcion = "Trabajos registrados y estado de atención.";
                    listado.Columnas = ["Orden", "Cliente", "Fecha", "Estado", "Total acordado"];
                    var ordenes = await (from orden in contexto.Ordenes.AsNoTracking() join cliente in contexto.Clientes on orden.IdentificadorCliente equals cliente.Identificador orderby orden.Fecha descending select new ResumenOrden(orden.Identificador, cliente.Nombre + " " + cliente.Apellido, orden.Fecha, orden.Estado, orden.Total)).Take(201).ToListAsync(cancelacion);
                    listado.Filas = ordenes.Select(orden => new[] { $"OT-{orden.Identificador:0000}", orden.Cliente, orden.Fecha.ToString("dd/MM/yyyy"), ModeloPanel.EstadoNormalizado(orden.Estado), $"Bs {orden.Total:N2}" }).ToList(); break;
                case "clientes":
                    listado.Titulo = "Clientes"; listado.Descripcion = "Personas registradas en el taller."; listado.Columnas = ["Código", "Nombre", "Apellido"];
                    listado.Filas = (await contexto.Clientes.AsNoTracking().OrderBy(cliente => cliente.Nombre).Take(201).ToListAsync(cancelacion)).Select(cliente => new[] { cliente.Identificador.ToString(), cliente.Nombre, cliente.Apellido }).ToList(); break;
                case "inventario":
                    listado.Titulo = "Inventario"; listado.Descripcion = "Existencias por material y almacén."; listado.Columnas = ["Material", "Almacén", "Disponible", "Mínimo", "Situación"];
                    var existencias = await (from existencia in contexto.Existencias.AsNoTracking() join insumo in contexto.Insumos on existencia.IdentificadorInsumo equals insumo.Identificador join almacen in contexto.Almacenes on existencia.IdentificadorAlmacen equals almacen.Identificador orderby insumo.Nombre select new ResumenExistencia(insumo.Nombre, almacen.Nombre, existencia.CantidadActual, existencia.CantidadMinima)).Take(201).ToListAsync(cancelacion);
                    listado.Filas = existencias.Select(existencia => new[] { existencia.Insumo, existencia.Almacen, existencia.Cantidad.ToString("N2"), existencia.Minimo.ToString("N2"), existencia.Cantidad <= existencia.Minimo ? "Reponer" : "Disponible" }).ToList(); break;
                case "compras":
                    listado.Titulo = "Compras de materiales"; listado.Descripcion = "Importes registrados; no representan pagos realizados."; listado.Columnas = ["Código", "Descripción", "Fecha", "Estado", "Importe"];
                    listado.Filas = (await contexto.Compras.AsNoTracking().OrderByDescending(compra => compra.Fecha).Take(201).ToListAsync(cancelacion)).Select(compra => new[] { compra.Identificador.ToString(), compra.Descripcion, compra.Fecha.ToString("dd/MM/yyyy"), compra.Estado, $"Bs {compra.Total:N2}" }).ToList(); break;
                case "personal":
                    listado.Titulo = "Personal del taller"; listado.Descripcion = "Equipo y especialidades registradas."; listado.Columnas = ["Código", "Nombre", "Especialidad", "Cargo"];
                    listado.Filas = (await contexto.Trabajadores.AsNoTracking().OrderBy(trabajador => trabajador.Nombre).Take(201).ToListAsync(cancelacion)).Select(trabajador => new[] { trabajador.Identificador.ToString(), trabajador.Nombre, trabajador.Especialidad, trabajador.Cargo }).ToList(); break;
                case "servicios":
                    listado.Titulo = "Servicios"; listado.Descripcion = "Catálogo de trabajos y costos base."; listado.Columnas = ["Código", "Servicio", "Descripción", "Costo base"];
                    listado.Filas = (await contexto.Servicios.AsNoTracking().OrderBy(servicio => servicio.Nombre).Take(201).ToListAsync(cancelacion)).Select(servicio => new[] { servicio.Identificador.ToString(), servicio.Nombre, servicio.Descripcion, $"Bs {servicio.Costo:N2}" }).ToList(); break;
                case "chatas":
                    listado.Titulo = "Chatas y remolques"; listado.Descripcion = "Unidades registradas y su propietario."; listado.Columnas = ["Placa", "Marca", "Color", "Cliente"];
                    var remolques = await (from remolque in contexto.Remolques.AsNoTracking() join cliente in contexto.Clientes on remolque.IdentificadorCliente equals cliente.Identificador orderby remolque.Placa select new { remolque.Placa, remolque.Marca, remolque.Color, Cliente = cliente.Nombre + " " + cliente.Apellido }).Take(201).ToListAsync(cancelacion);
                    listado.Filas = remolques.Select(remolque => new[] { remolque.Placa, remolque.Marca, remolque.Color, remolque.Cliente }).ToList(); break;
                default: return null;
            }
            listado.LimiteAlcanzado = listado.Filas.Count > 200;
            listado.Filas = listado.Filas.Take(200).ToList();
        }
        catch (Exception excepcion) when (excepcion is not OperationCanceledException) { registro.LogError(excepcion, "No fue posible consultar {Modulo}.", modulo); listado.ConexionDisponible = false; listado.Filas = []; }
        return listado;
    }
}
