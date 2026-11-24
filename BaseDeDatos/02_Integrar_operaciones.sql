USE [TALLER_RIOS_RESPALDO];
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME()<>N'TALLER_RIOS_RESPALDO' THROW 51000,'Este ajuste es exclusivo de la base separada del respaldo.',1;
IF OBJECT_ID(N'dbo.MovimientoInsumo') IS NOT NULL BEGIN PRINT 'La integración ya fue aplicada.'; RETURN; END;
BEGIN TRY
BEGIN TRANSACTION;
IF EXISTS(SELECT 1 FROM dbo.Stock GROUP BY Almacen_ID_Almacen,Insumo_ID_Insumo HAVING COUNT(*)>1) THROW 51000,'Hay existencias duplicadas; revisarlas antes de integrar.',1;
IF EXISTS(SELECT 1 FROM dbo.RolFunc GROUP BY Rol_ID_Rol,Funcion_ID_Funcion HAVING COUNT(*)>1) THROW 51000,'Hay permisos duplicados; revisarlos antes de integrar.',1;
ALTER TABLE dbo.OrdenDeTrab ALTER COLUMN Trabajador_ID_Trabajador int NULL;
ALTER TABLE dbo.OrdenDeTrab ALTER COLUMN Insumo_ID_Insumo int NULL;
ALTER TABLE dbo.DetalleComp ALTER COLUMN Insumo_ID_Insumo int NULL;
ALTER TABLE dbo.Servicio ALTER COLUMN CostoBs decimal(31,2) NOT NULL;
ALTER TABLE dbo.OrdenDeTrab ADD Remolque_ID_Remolque int NULL,Semi_ID_Semi int NULL,UsuarioRegistro_ID_Usuario int NULL,Observaciones varchar(1000) NOT NULL CONSTRAINT DF_Orden_Observaciones DEFAULT(''),FechaFinalizacion datetime2 NULL,CodigoOperacion uniqueidentifier NOT NULL CONSTRAINT DF_Orden_Codigo DEFAULT NEWID();
ALTER TABLE dbo.Compra ADD Tipo varchar(20) NOT NULL CONSTRAINT DF_Compra_Tipo DEFAULT('Compra'),UsuarioRegistro_ID_Usuario int NULL,FechaPago datetime2 NULL,MotivoAnulacion varchar(250) NULL,CodigoOperacion uniqueidentifier NOT NULL CONSTRAINT DF_Compra_Codigo DEFAULT NEWID();
ALTER TABLE dbo.DetalleOrd ADD PrecioPactado decimal(18,2) NOT NULL CONSTRAINT DF_DetalleOrd_Precio DEFAULT(0),Anulado bit NOT NULL CONSTRAINT DF_DetalleOrd_Anulado DEFAULT(0),CodigoOperacion uniqueidentifier NOT NULL CONSTRAINT DF_DetalleOrd_Codigo DEFAULT NEWID();
ALTER TABLE dbo.DetalleComp ADD Almacen_ID_Almacen int NULL,Concepto varchar(250) NOT NULL CONSTRAINT DF_DetalleComp_Concepto DEFAULT(''),Anulado bit NOT NULL CONSTRAINT DF_DetalleComp_Anulado DEFAULT(0),CodigoOperacion uniqueidentifier NOT NULL CONSTRAINT DF_DetalleComp_Codigo DEFAULT NEWID();
ALTER TABLE dbo.Insumo ADD UnidadMedida varchar(20) NOT NULL CONSTRAINT DF_Insumo_Unidad DEFAULT('Unidad');
EXEC(N'UPDATE dbo.DetalleOrd SET PrecioPactado=CASE WHEN Cantidad>0 THEN ROUND(Subtotal/Cantidad,2) ELSE 0 END;');
UPDATE dbo.OrdenDeTrab SET Estado=CASE WHEN LOWER(LTRIM(RTRIM(Estado))) IN ('pendiente','en espera','espera','registrada','abierta') THEN 'En espera' WHEN LOWER(LTRIM(RTRIM(Estado))) IN ('activa','activo','en proceso','en progreso','iniciada') THEN 'Activa' WHEN LOWER(LTRIM(RTRIM(Estado))) IN ('terminada','terminado','finalizada','finalizado','completada','completado') THEN 'Terminada' ELSE Estado END;
UPDATE dbo.Compra SET Estado=CASE WHEN LOWER(Estado) IN ('pagada','pagado','confirmada','confirmado','completada') THEN 'Confirmada' WHEN LOWER(Estado) IN ('anulada','anulado','cancelada','cancelado') THEN 'Anulada' ELSE 'Borrador' END;
EXEC(N'UPDATE dbo.Compra SET FechaPago=FechaCmp WHERE Estado=''Confirmada'';');
ALTER TABLE dbo.OrdenDeTrab ADD CONSTRAINT FK_Orden_Remolque FOREIGN KEY(Remolque_ID_Remolque) REFERENCES dbo.Remolque(ID_Remolque),CONSTRAINT FK_Orden_Semi FOREIGN KEY(Semi_ID_Semi) REFERENCES dbo.Semi(ID_Semi),CONSTRAINT FK_Orden_UsuarioRegistro FOREIGN KEY(UsuarioRegistro_ID_Usuario) REFERENCES dbo.Usuario(ID_Usuario);
ALTER TABLE dbo.Compra ADD CONSTRAINT FK_Compra_UsuarioRegistro FOREIGN KEY(UsuarioRegistro_ID_Usuario) REFERENCES dbo.Usuario(ID_Usuario);
ALTER TABLE dbo.DetalleComp ADD CONSTRAINT FK_DetalleComp_Almacen FOREIGN KEY(Almacen_ID_Almacen) REFERENCES dbo.Almacen(ID_Almacen);
CREATE TABLE dbo.MovimientoInsumo(
 ID_MovimientoInsumo int IDENTITY PRIMARY KEY,Stock_ID_Stock int NOT NULL,OrdenDeTrab_ID_OrdenDeTrab int NULL,DetalleComp_ID_DetalleComp int NULL,Usuario_ID_Usuario int NOT NULL,
 Tipo varchar(30) NOT NULL,Cantidad decimal(20,2) NOT NULL,PrecioCosto decimal(18,2) NOT NULL,Fecha datetime2 NOT NULL,Motivo varchar(250) NOT NULL,CodigoOperacion uniqueidentifier NOT NULL,MovimientoOrigen_ID int NULL,
 CONSTRAINT FK_Movimiento_Stock FOREIGN KEY(Stock_ID_Stock) REFERENCES dbo.Stock(ID_Stock),
 CONSTRAINT FK_Movimiento_Orden FOREIGN KEY(OrdenDeTrab_ID_OrdenDeTrab) REFERENCES dbo.OrdenDeTrab(ID_OrdenDeTrab),
 CONSTRAINT FK_Movimiento_Detalle FOREIGN KEY(DetalleComp_ID_DetalleComp) REFERENCES dbo.DetalleComp(ID_DetalleComp),
 CONSTRAINT FK_Movimiento_Usuario FOREIGN KEY(Usuario_ID_Usuario) REFERENCES dbo.Usuario(ID_Usuario),
 CONSTRAINT FK_Movimiento_Origen FOREIGN KEY(MovimientoOrigen_ID) REFERENCES dbo.MovimientoInsumo(ID_MovimientoInsumo),CONSTRAINT UQ_Movimiento_Codigo UNIQUE(CodigoOperacion)
);
CREATE TABLE dbo.CobroOrden(
 ID_CobroOrden int IDENTITY PRIMARY KEY,OrdenDeTrab_ID_OrdenDeTrab int NOT NULL,Usuario_ID_Usuario int NOT NULL,Importe decimal(10,2) NOT NULL,Medio varchar(30) NOT NULL,Referencia varchar(100) NOT NULL,Fecha datetime2 NOT NULL,Anulado bit NOT NULL,MotivoAnulacion varchar(250) NULL,CodigoOperacion uniqueidentifier NOT NULL,
 CONSTRAINT FK_Cobro_Orden FOREIGN KEY(OrdenDeTrab_ID_OrdenDeTrab) REFERENCES dbo.OrdenDeTrab(ID_OrdenDeTrab),CONSTRAINT FK_Cobro_Usuario FOREIGN KEY(Usuario_ID_Usuario) REFERENCES dbo.Usuario(ID_Usuario),CONSTRAINT UQ_Cobro_Codigo UNIQUE(CodigoOperacion),CONSTRAINT CK_Cobro_Positivo CHECK(Importe>0)
);
CREATE UNIQUE INDEX UX_Stock_InsumoAlmacen ON dbo.Stock(Almacen_ID_Almacen,Insumo_ID_Insumo);
CREATE UNIQUE INDEX UX_Rol_Funcion ON dbo.RolFunc(Rol_ID_Rol,Funcion_ID_Funcion);
CREATE UNIQUE INDEX UX_Movimiento_Reversion ON dbo.MovimientoInsumo(MovimientoOrigen_ID) WHERE MovimientoOrigen_ID IS NOT NULL;
CREATE UNIQUE INDEX UX_Orden_Codigo ON dbo.OrdenDeTrab(CodigoOperacion);
CREATE UNIQUE INDEX UX_Compra_Codigo ON dbo.Compra(CodigoOperacion);
CREATE UNIQUE INDEX UX_DetalleOrd_Codigo ON dbo.DetalleOrd(CodigoOperacion);
CREATE UNIQUE INDEX UX_DetalleComp_Codigo ON dbo.DetalleComp(CodigoOperacion);
ALTER TABLE dbo.Stock ADD CONSTRAINT CK_Stock_NoNegativo CHECK(CantidadAct>=0);
IF NOT EXISTS(SELECT 1 FROM dbo.Funcion WHERE Nombre='Reportes') INSERT dbo.Funcion(Nombre,Descripcion) VALUES('Reportes','Indicadores generales y cartera');
IF NOT EXISTS(SELECT 1 FROM dbo.Funcion WHERE Nombre='CobroOrden') INSERT dbo.Funcion(Nombre,Descripcion) VALUES('CobroOrden','Cobros, abonos y anulaciones de pagos de órdenes');
IF NOT EXISTS(SELECT 1 FROM dbo.Funcion WHERE Nombre='MovimientoInsumo') INSERT dbo.Funcion(Nombre,Descripcion) VALUES('MovimientoInsumo','Consumos, ajustes y devoluciones de insumos');
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
THROW;
END CATCH;
