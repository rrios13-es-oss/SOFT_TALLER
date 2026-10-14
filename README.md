# TALLER RIOS · Gestión integral

Sistema web para la administración de un taller, desarrollado en C#, ASP.NET Core MVC, SQL Server y Entity Framework Core. La interfaz utiliza HTML, CSS, JavaScript, Bootstrap 5 y Chart.js. YARP conecta el asistente con la API local de DeepSeek. Solución para Visual Studio 2026 y .NET 10.

## Estado de esta versión

Esta entrega incorpora el código existente: consultas de 19 tablas, registro y edición de 18 entidades, acceso con contraseña cifrada, permisos por rol y bitácora. Los nuevos flujos de órdenes, consumo de insumos, abonos, compras y cartera están especificados en `Documentacion/Alcance_siguiente_version.md`. El prediseño presenta dos alternativas para aprobación; todavía no sustituye la interfaz de la aplicación.

Los cinco módulos acordados son Administración, Clientes y unidades, Órdenes y servicios, Inventario y compras y Reportes. La siguiente versión tendrá navegación directa, sin submenús, y un interruptor de día y noche. El modo diurno conservará la paleta del sistema; el nocturno usará grises.

## Abrir en Visual Studio

1. Abrir `TALLER_RIOS.slnx`, que incluye `SOFT_TALLER` y `API_TALLER`.
2. Usar .NET 10 y el componente de desarrollo web de Visual Studio 2026.
3. Configurar la instancia de SQL Server en `SOFT_TALLER/appsettings.json`. Por defecto se utiliza la instancia local, base `TALLER_RIOS` y autenticación integrada de Windows.
4. Si esa base ya existe, conservarla. `BaseDeDatos/01_Esquema_base.sql` permite crear únicamente una base vacía con el esquema vigente; no contiene usuarios ni datos del taller.
5. Compilar y ejecutar desde la raíz del repositorio:

```powershell
dotnet restore TALLER_RIOS.slnx
dotnet build TALLER_RIOS.slnx --no-restore
.\Iniciar-Taller.ps1 -SinCompilar
```

Web: http://localhost:5012. API local: http://127.0.0.1:5013. El iniciador conserva los servicios existentes si sus puertos están ocupados. Para revisar una copia simultáneamente, ejecutar cada proyecto con puertos diferentes y ajustar `ApiTaller:Direccion`.

En una instalación sin usuarios, entrar a `/Acceso/Configurar` e ingresar los datos reales del taller y del primer administrador. En una instalación existente, utilizar `/Acceso/Iniciar`.

## Clave del asistente

La clave de DeepSeek se configura en el equipo de ejecución, no en GitHub:

```powershell
dotnet user-secrets set "DeepSeek:ClaveApi" "CLAVE_PERSONAL" --project API_TALLER
```

También se puede utilizar la variable `DeepSeek__ClaveApi`. El modelo se configura en `API_TALLER/appsettings.json`. La API recibe únicamente la consulta escrita; no envía tablas de SQL automáticamente. Sin clave, el asistente informa que falta configuración.

## Organización

- `SOFT_TALLER/Controllers`, `Modelos`, `Datos`, `Servicios` y `Views`: aplicación MVC y acceso a SQL.
- `SOFT_TALLER/wwwroot`: estilos, scripts y bibliotecas locales con sus licencias.
- `API_TALLER`: integración con el proveedor del asistente.
- `BaseDeDatos`: estructura SQL sin datos personales ni credenciales.
- `Documentacion`: alcance funcional, decisiones y prediseño pendiente de aprobación.

La solución no elimina físicamente los registros desde las pantallas de gestión. La bitácora permite consultar las operaciones; no representa una copia de todas las versiones anteriores de cada campo.

