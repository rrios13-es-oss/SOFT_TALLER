# Proformas al finalizar órdenes

Implementación del 24 de noviembre de 2026. El diseño corresponde a la propuesta aprobada: logo del soldador con engranaje azul, datos del cliente y de la unidad, detalle de servicios y resumen económico a la derecha. Impresión en la mitad superior de A2 vertical (420 × 297 mm).

## Funcionamiento

Al terminar una orden activa, `ServicioOperaciones.EstadoOrdenAsync` valida sus servicios y llama a `ServicioProformas.GuardarCierreAsync` dentro de la transacción de cierre. Se consultan los datos relacionados, los servicios vigentes y los cobros no anulados. Se conserva una copia de esos datos en JSON, el logo, el archivo Excel y su SHA-256 en `ProformaOrden`. Un fallo de generación o guardado revierte toda la operación.

La relación única por orden impide duplicados. Los cambios posteriores a servicios del catálogo, cliente, taller o abonos no alteran los datos ni el archivo original guardado. La cartera mantiene los cobros actuales; el documento muestra el estado económico en su fecha de emisión. Para archivos anteriores a la versión de formato 2, la descarga aplica el marco a una copia en memoria, sin sustituir el original ni su SHA-256 en SQL.

Las órdenes antiguas ya terminadas tienen un botón para emitir su primera proforma con los datos disponibles en ese momento. No se atribuye esa captura al cierre histórico: la vista la identifica como emisión posterior.

## Archivos principales

- `Modelos/ModelosProforma.cs`: archivo persistido, copia de los datos y líneas de servicios.
- `Datos/ContextoTaller.cs`: relaciones con orden/usuario, tipos SQL y restricción de una proforma por orden.
- `Servicios/ServicioProformas.cs`: captura de datos y archivo dentro del cierre.
- `Servicios/GeneradorExcelProforma.cs`: generación del `.xlsx` con ClosedXML, logo incorporado, números tipados, fórmulas de subtotales/saldo y configuración de impresión.
- `Controllers/ProformasController.cs`: vista, descarga, logo e emisión de órdenes antiguas.
- `Views/Proformas` y `wwwroot/css/proforma.css`: vista del documento y estilos de impresión A2. La vista ajusta su escala en pantalla y recupera el tamaño físico al imprimir.
- `Recursos/logo-proforma-v1.png`: logo elegido, incorporado como recurso del ensamblado.
- `BaseDeDatos/03_Proformas_orden.sql`: creación no destructiva de la tabla. No contiene registros del taller.

## Protección y conservación

Las rutas requieren sesión, consulta de órdenes y consulta de cobros. Emitir una orden antigua también exige editar órdenes y un token antifalsificación. No hay un endpoint para sustituir el archivo guardado ni borrar la proforma. Las descargas no usan carpetas públicas: el archivo se devuelve desde SQL después de validar permisos. Los textos de clientes se guardan en Excel como valores literales, incluso si comienzan con `=`.

La emisión no suma nuevamente los insumos de inventario al total de los servicios. La proforma conserva la lógica económica de la orden; no genera otro cobro ni una nueva entrada de dinero.

## Verificación realizada

- Compilación del proyecto instalado y de la solución preparada para GitHub: cero errores y advertencias.
- Pruebas de negocio con escrituras solo en SQLite temporal: cierre y emisión automáticos, integridad SHA-256, repetición sin duplicar, datos y bytes históricos conservados, reversión completa si falla la escritura de la proforma y reintento posterior.
- Verificación del Excel con ClosedXML: subtotales, total, abonos, saldo, logo y papel A2. Once servicios generan tres páginas con cuatro líneas como máximo por página.
- Pruebas HTTP: ficha, documento, logo y Excel; descargas repetidas idénticas; emisión sin token rechazada con HTTP 400; consulta de proforma inexistente en orden activa devuelve 404.
- Revisión visual en navegador, apertura real en Microsoft Excel e impresión mediante Microsoft Print to PDF. El archivo resultante conserva A2 y deja libre la parte inferior.
- Se respaldó y verificó la base antes de añadir la tabla; no se finalizaron órdenes del usuario durante las pruebas.

El paquete requiere una impresora o un controlador compatible con A2 para respetar las medidas. Los cambios externos realizados sobre una copia descargada del Excel no actualizan SQL ni reemplazan el documento guardado. La exportación incluye observaciones normalizadas a un párrafo para mantener la legibilidad del formato.

Referencia de la biblioteca: <https://docs.closedxml.io/en/latest/>.

## Margen de la proforma

Actualización del 24 de noviembre de 2026: marco fino azul `#5a7fa8` alrededor del documento, separado del contenido. La vista web sitúa el marco a 6 mm del borde de la media hoja. En Excel se enmarca `A1:Z48`, con área de impresión `A1:Z96` y márgenes de 0,4 pulgadas; se conserva A2 vertical y la mitad inferior libre.

Las nuevas proformas usan `VersionFormato = 2`. Las anteriores reciben el mismo marco al descargar una copia, conservando su contenido, fórmulas, logo y original almacenado. No se requiere una migración de SQL ni se modifican importes, cobros o estados de órdenes. Se verificaron el marco, el formato de papel y la conservación de valores y fórmulas, además de revisar la vista en navegador con datos de prueba.
