# Alcance de la siguiente versión de TALLER RIOS

Estado: requisitos definidos por el usuario; distribución visual pendiente de aprobación. El prototipo es una vista local y no registra datos ni llama a SQL o DeepSeek.

## Diseño que se debe elegir

**Lateral compacta**: navegación permanente con cinco módulos; el contenido abre directamente un resumen con tarjetas de entidades. Encabezado pequeño, tablas más amplias y fichas con acciones junto al registro.

**Barra superior**: los cinco módulos se ubican arriba y se aprovecha todo el ancho para tarjetas y tablas. En celular los accesos se distribuyen en filas.

Ambas incluyen Inicio como acceso al panel, además de los cinco módulos; no incluyen submenús. Conservar los colores diurnos de SOFT_TALLER: fondo #f0f2f5, lateral #2d3550, profundo #252a42, acento #5a7fa8, acento claro #7a9fc8, blanco #ffffff y bordes #dde3ec. La propuesta nocturna usa fondo #17191d, navegación #202226, paneles #25282d, bordes #3e434c y texto claro #e8e9ec.

## Pantallas y correspondencia con las 19 tablas

| Módulo | Pantallas visibles | Tablas existentes utilizadas |
|---|---|---|
| Administración | Datos del taller, Usuarios, Roles, Funciones y permisos, Personal, Bitácora | Taller, Usuario, Rol, Funcion, RolFunc, Trabajador, Bitacora |
| Clientes y unidades | Clientes, Remolques, Semirremolques | Cliente, Remolque, Semi |
| Órdenes y servicios | Órdenes de trabajo, Servicios, Categorías | OrdenDeTrab, DetalleOrd dentro de la orden, Servicio, Categoria |
| Inventario y compras | Insumos y existencias, Almacenes, Compras y gastos | Insumo, Stock dentro del insumo, Almacen, Compra, DetalleComp dentro de la compra |
| Reportes | Indicador general, Cartera, Historial de operaciones, Asistente del taller | Consultas agregadas de las entidades anteriores; API local para el asistente |

Cada catálogo editable debe tener su propio listado, registro y edición. Bitácora e historial son de consulta. Roles incluyen una matriz de consultar, registrar, editar y anular por función; los permisos se comprueban en el servidor. La anulación conserva referencias e historial, en lugar de borrar registros utilizados.

## Clientes y unidades

Conservar registros separados. Seleccionar el cliente y la unidad al crear la orden. Validar que el remolque pertenezca al cliente y que el semirremolque corresponda al remolque elegido. Desde la ficha de cada registro consultar sus órdenes y su historial técnico. Registrar una unidad nueva desde el flujo de la orden debe reutilizar las mismas entidades y validaciones del catálogo.

## Órdenes y servicios

Estados: En espera, Activa y Terminada. Crear una orden en espera; iniciar el trabajo; permitir varios servicios mientras esté activa; terminar conservando su detalle. La ficha contiene Servicios, Insumos utilizados, Cobros e Historial. No hay una pantalla de detalle de orden independiente en el menú.

Cada detalle conserva cantidad y precio pactado, aunque el precio del catálogo cambie después. Calcular subtotal y total en el servidor. Servicios tienen precio en bolivianos y selector de categoría. Las órdenes terminadas mantienen su información y pueden tener un saldo pendiente; el estado técnico y el estado de cobro son independientes.

## Inventario y compras

La ficha del insumo contiene el stock por almacén, mínimo, fecha de actualización y movimientos. Almacenes mantienen su propio catálogo. Registrar un consumo en una orden activa debe descontar la cantidad del almacén elegido, comprobar disponibilidad y guardar el movimiento y la bitácora en la misma transacción. Evitar existencias negativas y descuentos repetidos por reenvío del formulario.

Compras incluyen su detalle de insumos, cantidades, precios y almacén de destino. Confirmar una compra registra el egreso y agrega existencias una sola vez. Los gastos del taller sin insumos deben conservar concepto e importe y no incrementar stock. Anular o corregir una operación debe producir su reversión con motivo y usuario, sin borrar el movimiento original.

## Cartera: decisión confirmada por el usuario

**Ingresos = dinero efectivamente cobrado de las órdenes.** Registrar pagos completos o varios abonos dentro de cada orden, con fecha, importe, medio de pago, referencia y usuario. Mostrar total de la orden, cobrado y saldo pendiente; impedir abonos que excedan el saldo y conservar las anulaciones.

**Egresos = compras y gastos confirmados como pagados. Saldo neto = ingresos cobrados menos egresos.** Una orden terminada y todavía no pagada no debe aumentar los ingresos. Los consumos de insumos tampoco son otro egreso de caja: el dinero salió al pagar la compra, evitando contarlo dos veces.

## Reportes

Indicador general: órdenes en espera, activas y terminadas, usuarios activos, contador total de órdenes, ingresos cobrados, egresos por compras y gastos y saldo neto. Filtros de fechas Desde/Hasta y usuario. Usar el día completo de Hasta y el usuario que registró la orden; marcar registros antiguos sin usuario si los hubiera.

Cartera: resumen de cobros, compras/gastos, neto y pendientes; movimientos de ingresos y egresos. Historial de operaciones: fecha, usuario, acción y referencia. Asistente: mantener API local, YARP y clave externa al repositorio.

## Ampliaciones necesarias en SQL

Las 19 tablas son la base del proyecto. No contienen todos los datos requeridos para estos flujos; ocultar detalles en el menú no sustituye sus relaciones.

1. OrdenDeTrab: referencias a Remolque, Semi y usuario de registro, además de observaciones. Validar pertenencia de la unidad al cliente. Conservar registros antiguos; dejar el insumo de cabecera como referencia heredada y trasladar los consumos múltiples al registro de movimientos.
2. DetalleOrd: precio pactado por servicio para calcular subtotal sin perder el valor acordado.
3. DetalleComp: almacén de destino y concepto de gasto. Compra: distinguir compra de insumos de gasto del taller y estado de pago/confirmación.
4. Nueva tabla **MovimientoInsumo**: entrada, consumo, ajuste o reversión, existencia afectada, orden/compra origen, cantidad, costo, usuario, fecha y referencia de operación para evitar duplicados.
5. Nueva tabla **CobroOrden**: orden, importe, medio de pago, referencia, usuario, fecha y datos de anulación. Los abonos no se pueden deducir del total de OrdenDeTrab.
6. Restricciones e índices: existencia única por insumo/almacén, permiso único por rol/función y referencias válidas. Comprobar duplicados existentes antes de crear índices.

Las ampliaciones se implementarán con un script de migración revisado, respaldo previo, validación y pruebas en una base de prueba. Esta entrega de prediseño no ejecuta esas ampliaciones sobre la base del taller.

## Verificación de la implementación posterior

- Crear una orden con cliente y unidad y consultar su historial.
- Agregar varios servicios conservando sus precios pactados; verificar estados y total calculado.
- Consumir insumos de distintos almacenes y comprobar que no se admite stock insuficiente ni un descuento duplicado.
- Confirmar compras con varios detalles y comprobar entrada de stock y egreso una sola vez; un gasto no agrega stock.
- Registrar dos abonos, verificar saldo pendiente y que terminar la orden no se cuente como ingreso adicional.
- Filtrar indicadores por fecha y usuario y comparar totales con cobros y egresos registrados.
- Comprobar permisos de consulta y edición, bitácora y apariencia diurna/nocturna en escritorio y celular.
