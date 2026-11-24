# TALLER RIOS · Gestión integral

Sistema en C#, ASP.NET Core MVC y SQL Server para clientes, unidades, órdenes de trabajo, servicios, inventario, compras, cobros y reportes. Incluye Bootstrap 5, Chart.js, Entity Framework Core y YARP para el asistente local de DeepSeek.

## Proformas en Excel

Al pasar una orden activa a **Terminada**, se guardan en la misma transacción su cierre y una proforma con los datos del taller, cliente, unidad, servicios, precios pactados, total, abonos y saldo de ese momento. El documento incorpora el logo elegido y el diseño aprobado en azul marino y azul acero.

La ficha de la orden terminada ofrece **Descargar proforma Excel** y **Ver e imprimir proforma**. El archivo y la copia de los datos se guardan en SQL Server, con una huella SHA-256; descargarlo otra vez conserva exactamente el archivo emitido. Los cobros posteriores continúan actualizando la cartera y no reescriben la proforma histórica.

Formato de impresión: **A2 vertical, mitad superior de 420 × 297 mm**. La parte inferior queda libre. Excel guarda el papel y el área de impresión; la vista web también permite imprimir o guardar como PDF desde el navegador. Para muchas líneas se crean páginas de continuación, con hasta cuatro servicios por página y el total general identificado. La impresora o el controlador debe admitir A2 para respetar la medida física.

Las órdenes terminadas antes de esta función pueden emitir su primera proforma mediante un botón específico. Se identifica como emisión posterior y usa los datos disponibles al emitir. Se requiere permiso de edición de órdenes y consulta de cobros. Las nuevas órdenes guardan la proforma automáticamente.

Los insumos descontados del inventario no se suman nuevamente al precio de la orden: el total proviene de los servicios registrados. Las observaciones permiten reflejar lo acordado con el cliente.

## Abrir y ejecutar

1. Instalar .NET 10 y SQL Server. Abrir `TALLER_RIOS.slnx` en Visual Studio con desarrollo web.
2. La configuración predeterminada usa SQL Server local (`Server=.`), seguridad integrada de Windows y base **TALLER_RIOS_RESPALDO**. Ajustar `SOFT_TALLER/appsettings.json` a la instalación propia sin guardar contraseñas en Git.
3. Para una base nueva y vacía, ejecutar en este orden:

```powershell
sqlcmd -S . -E -b -i BaseDeDatos/01_Esquema_base.sql
sqlcmd -S . -E -b -i BaseDeDatos/02_Integrar_operaciones.sql
sqlcmd -S . -E -b -i BaseDeDatos/03_Proformas_orden.sql
```

El primer script se detiene si ya hay tablas; los ajustes detectan su aplicación previa. Una instalación con las operaciones integradas solo necesita el tercer script. Respaldar la base propia antes de aplicar cambios. **No ejecutar el esquema base sobre una base con información.** No hay migraciones automáticas al iniciar.

```powershell
dotnet restore TALLER_RIOS.slnx
dotnet build TALLER_RIOS.slnx --no-restore
.\Iniciar-Taller.ps1 -SinCompilar
```

Web: <http://localhost:5022/>. API local: <http://127.0.0.1:5023/>. En una instalación nueva se crea la primera cuenta desde la configuración inicial. El repositorio no incluye cuentas, contraseñas, registros del taller ni archivos de base de datos.

## Módulos

- Administración: taller, usuarios, roles, funciones, personal y bitácora.
- Clientes y unidades: clientes, remolques y semirremolques con sus registros.
- Órdenes y servicios: estados, varios servicios por orden activa, precios históricos, consumos, abonos y proformas.
- Inventario y compras: insumos, stock por almacén, movimientos, compras y gastos.
- Reportes: indicadores, filtros por fechas/usuario, cartera por dinero cobrado, historial y asistente.

El panel general incluye un atajo **Registrar orden**, navegación directa de cinco módulos y modo diurno/nocturno. Las escrituras validan permisos y usan transacciones; no se eliminan físicamente los movimientos económicos.

## Pruebas

```powershell
dotnet run --project Pruebas/Pruebas.csproj
```

Las pruebas de negocio escriben solo en SQLite temporal en memoria. Cubren servicios, precios, stock, reversión, compras, gastos, abonos, permisos, filtros, proformas automáticas, conservación de datos, cierres repetidos, reversión si falla el guardado del documento y continuación de documentos extensos. No usan cuentas reales ni incluyen acceso automático al proyecto web. Si se establece la variable `EXPORTAR_MUESTRA_PROFORMA=1`, también generan un Excel de muestra en `outputs/`, carpeta excluida de Git.

## Asistente

La API obtiene `DeepSeek:ClaveApi` de secretos de desarrollo o de la variable `DeepSeek__ClaveApi` del servidor. La clave no forma parte del repositorio. YARP conecta la web con la API local. El asistente no lee ni modifica los datos del taller.

## Documentación histórica

Los documentos de prediseño y alcance de octubre se conservan como antecedentes. La implementación vigente es la descrita en este README, incluyendo operaciones y proformas. No se publican respaldos `.bak`, archivos MDF/LDF, secretos, archivos de usuario, registros de ejecución ni documentos con datos reales.
