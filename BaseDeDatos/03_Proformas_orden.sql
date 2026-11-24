USE [TALLER_RIOS_RESPALDO];
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF DB_NAME()<>N'TALLER_RIOS_RESPALDO' THROW 51000,'Este ajuste corresponde solamente a la base del respaldo.',1;
IF OBJECT_ID(N'dbo.ProformaOrden',N'U') IS NOT NULL BEGIN PRINT 'ProformaOrden ya existe.'; RETURN; END;
BEGIN TRY
BEGIN TRANSACTION;
CREATE TABLE dbo.ProformaOrden (
 ID_ProformaOrden int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProformaOrden PRIMARY KEY,
 OrdenDeTrab_ID_OrdenDeTrab int NOT NULL,
 Usuario_ID_Usuario int NOT NULL,
 FechaEmision datetime2 NOT NULL,
 VersionFormato int NOT NULL,
 DatosJson nvarchar(max) NOT NULL,
 ArchivoExcel varbinary(max) NOT NULL,
 LogoPng varbinary(max) NOT NULL,
 HuellaExcel varchar(64) NOT NULL,
 CONSTRAINT FK_Proforma_Orden FOREIGN KEY(OrdenDeTrab_ID_OrdenDeTrab) REFERENCES dbo.OrdenDeTrab(ID_OrdenDeTrab),
 CONSTRAINT FK_Proforma_Usuario FOREIGN KEY(Usuario_ID_Usuario) REFERENCES dbo.Usuario(ID_Usuario),
 CONSTRAINT UQ_Proforma_Orden UNIQUE(OrdenDeTrab_ID_OrdenDeTrab),
 CONSTRAINT CK_Proforma_Archivo CHECK(DATALENGTH(ArchivoExcel)>0),
 CONSTRAINT CK_Proforma_Json CHECK(ISJSON(DatosJson)=1)
);
COMMIT;
PRINT 'Tabla de proformas creada sin cambiar órdenes ni datos existentes.';
END TRY
BEGIN CATCH
IF @@TRANCOUNT>0 ROLLBACK;
THROW;
END CATCH;
