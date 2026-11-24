-- Esquema vigente de TALLER RIOS. No incluye registros, usuarios ni claves.

-- Exclusivamente para una instalación vacía. No es una migración de la siguiente versión.

IF DB_ID(N'TALLER_RIOS_RESPALDO') IS NULL EXEC(N'CREATE DATABASE [TALLER_RIOS_RESPALDO]');

GO

USE [TALLER_RIOS_RESPALDO];

GO

SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'dbo') AND is_ms_shipped=0 AND name<>N'sysdiagrams')

    THROW 51000, 'La base ya contiene tablas. Conservar la instalación existente; este script no debe ejecutarse allí.', 1;

BEGIN TRY

BEGIN TRANSACTION;

CREATE TABLE [dbo].[Almacen] (
    [ID_Almacen] int IDENTITY(1,1) NOT NULL,
    [Ubicacion] varchar(50) NOT NULL,
    [Taller_ID_Taller] int NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    CONSTRAINT [Almacen_PK] PRIMARY KEY ([ID_Almacen])
);

CREATE TABLE [dbo].[Bitacora] (
    [ID_Bitacora] int IDENTITY(1,1) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    [Accion] varchar(20) NOT NULL,
    [Fecha] datetime NOT NULL,
    [Hora] datetime NOT NULL,
    [Usuario_ID_Usuario] int NOT NULL,
    CONSTRAINT [Bitacora_PK] PRIMARY KEY ([ID_Bitacora])
);

CREATE TABLE [dbo].[Categoria] (
    [ID_Categoria] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(50) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    [Estado] varchar(30) NOT NULL,
    CONSTRAINT [Categoria_PK] PRIMARY KEY ([ID_Categoria])
);

CREATE TABLE [dbo].[Cliente] (
    [ID_Cliente] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    [Apellido] varchar(30) NOT NULL,
    [CiNit] numeric(10,2) NOT NULL,
    [Telefono] numeric(10,2) NOT NULL,
    [Correo] varchar(30) NULL,
    CONSTRAINT [Cliente_PK] PRIMARY KEY ([ID_Cliente])
);

CREATE TABLE [dbo].[Compra] (
    [ID_Compra] int IDENTITY(1,1) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    [FechaCmp] datetime NOT NULL,
    [Estado] varchar(50) NOT NULL,
    [TotalCmp] numeric(10,2) NOT NULL,
    [NotIng] numeric(10,0) NOT NULL,
    CONSTRAINT [Compra_PK] PRIMARY KEY ([ID_Compra])
);

CREATE TABLE [dbo].[DetalleComp] (
    [ID_DetalleComp] int IDENTITY(1,1) NOT NULL,
    [Cantidad] numeric(10,2) NOT NULL,
    [PrecioUnt] numeric(10,2) NOT NULL,
    [Subtotal] numeric(10,2) NOT NULL,
    [Insumo_ID_Insumo] int NOT NULL,
    [Compra_ID_Compra] int NOT NULL,
    CONSTRAINT [DetalleComp_PK] PRIMARY KEY ([ID_DetalleComp])
);

CREATE TABLE [dbo].[DetalleOrd] (
    [ID_DetalleOrd] int IDENTITY(1,1) NOT NULL,
    [Cantidad] numeric(20,0) NOT NULL,
    [Subtotal] numeric(30,2) NOT NULL,
    [OrdenDeTrab_ID_OrdenDeTrab] int NOT NULL,
    [Servicio_ID_Servicio] int NOT NULL,
    CONSTRAINT [DetalleOrd_PK] PRIMARY KEY ([ID_DetalleOrd])
);

CREATE TABLE [dbo].[Funcion] (
    [ID_Funcion] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    CONSTRAINT [Funcion_PK] PRIMARY KEY ([ID_Funcion])
);

CREATE TABLE [dbo].[Insumo] (
    [ID_Insumo] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(30) NOT NULL,
    [Tipo] varchar(250) NULL,
    [Unidad] numeric(10,0) NOT NULL,
    [PrecioUnt] numeric(10,2) NOT NULL,
    CONSTRAINT [Insumo_PK] PRIMARY KEY ([ID_Insumo])
);

CREATE TABLE [dbo].[OrdenDeTrab] (
    [ID_OrdenDeTrab] int IDENTITY(1,1) NOT NULL,
    [Estado] varchar(250) NOT NULL,
    [Fecha] datetime NOT NULL,
    [Total] numeric(10,2) NOT NULL,
    [Trabajador_ID_Trabajador] int NOT NULL,
    [Insumo_ID_Insumo] int NOT NULL,
    [Cliente_ID_Cliente] int NOT NULL,
    CONSTRAINT [OrdenDeTrab_PK] PRIMARY KEY ([ID_OrdenDeTrab])
);

CREATE TABLE [dbo].[Remolque] (
    [ID_Remolque] int IDENTITY(1,1) NOT NULL,
    [Placa] varchar(10) NOT NULL,
    [Marca] varchar(20) NOT NULL,
    [Color] varchar(20) NOT NULL,
    [Cliente_ID_Cliente] int NOT NULL,
    CONSTRAINT [Remolque_PK] PRIMARY KEY ([ID_Remolque])
);

CREATE TABLE [dbo].[Rol] (
    [ID_Rol] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(50) NOT NULL,
    [Descripcion] varchar(200) NULL,
    CONSTRAINT [Rol_PK] PRIMARY KEY ([ID_Rol])
);

CREATE TABLE [dbo].[RolFunc] (
    [ID_RolFunc] int IDENTITY(1,1) NOT NULL,
    [Mostrar] bit NOT NULL,
    [Modificar] bit NOT NULL,
    [Eliminar] bit NOT NULL,
    [Guardar] bit NOT NULL,
    [Rol_ID_Rol] int NOT NULL,
    [Funcion_ID_Funcion] int NOT NULL,
    CONSTRAINT [RolFunc_PK] PRIMARY KEY ([ID_RolFunc])
);

CREATE TABLE [dbo].[Semi] (
    [ID_Semi] int IDENTITY(1,1) NOT NULL,
    [Codigo] varchar(30) NOT NULL,
    [CapacidadC] numeric(10,2) NOT NULL,
    [Estado] varchar(30) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    [Remolque_ID_Remolque] int NOT NULL,
    CONSTRAINT [Semi_PK] PRIMARY KEY ([ID_Semi])
);

CREATE TABLE [dbo].[Servicio] (
    [ID_Servicio] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    [Descripcion] varchar(250) NOT NULL,
    [CostoBs] numeric(30,1) NOT NULL,
    [Categoria_ID_Categoria] int NOT NULL,
    CONSTRAINT [Servicio_PK] PRIMARY KEY ([ID_Servicio])
);

CREATE TABLE [dbo].[Stock] (
    [ID_Stock] int IDENTITY(1,1) NOT NULL,
    [CantidadAct] numeric(20,2) NOT NULL,
    [PrecioBs] numeric(10,2) NOT NULL,
    [StockMin] numeric(10,2) NOT NULL,
    [FechaUltAct] datetime NOT NULL,
    [Almacen_ID_Almacen] int NOT NULL,
    [Insumo_ID_Insumo] int NOT NULL,
    CONSTRAINT [Stock_PK] PRIMARY KEY ([ID_Stock])
);

CREATE TABLE [dbo].[Taller] (
    [ID_Taller] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    [NitRuc] numeric(30,0) NOT NULL,
    [Direccion] varchar(100) NOT NULL,
    [Telefono] numeric(10,0) NOT NULL,
    CONSTRAINT [Taller_PK] PRIMARY KEY ([ID_Taller])
);

CREATE TABLE [dbo].[Trabajador] (
    [ID_Trabajador] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(20) NOT NULL,
    [Especialidad] varchar(30) NOT NULL,
    [Cargo] varchar(30) NOT NULL,
    [Taller_ID_Taller] int NOT NULL,
    CONSTRAINT [Trabajador_PK] PRIMARY KEY ([ID_Trabajador])
);

CREATE TABLE [dbo].[Usuario] (
    [ID_Usuario] int IDENTITY(1,1) NOT NULL,
    [Nombre] varchar(50) NOT NULL,
    [Contraseña] varchar(256) NOT NULL,
    [Correo] varchar(100) NOT NULL,
    [Estado] varchar(50) NOT NULL,
    [Taller_ID_Taller] int NOT NULL,
    [Rol_ID_Rol] int NOT NULL,
    CONSTRAINT [Usuario_PK] PRIMARY KEY ([ID_Usuario])
);

ALTER TABLE [dbo].[Almacen] WITH CHECK ADD CONSTRAINT [Almacen_Taller_FK] FOREIGN KEY ([Taller_ID_Taller]) REFERENCES [dbo].[Taller] ([ID_Taller]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Bitacora] WITH CHECK ADD CONSTRAINT [Bitacora_Usuario_FK] FOREIGN KEY ([Usuario_ID_Usuario]) REFERENCES [dbo].[Usuario] ([ID_Usuario]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[DetalleComp] WITH CHECK ADD CONSTRAINT [DetalleComp_Compra_FK] FOREIGN KEY ([Compra_ID_Compra]) REFERENCES [dbo].[Compra] ([ID_Compra]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[DetalleComp] WITH CHECK ADD CONSTRAINT [DetalleComp_Insumo_FK] FOREIGN KEY ([Insumo_ID_Insumo]) REFERENCES [dbo].[Insumo] ([ID_Insumo]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[DetalleOrd] WITH CHECK ADD CONSTRAINT [DetalleOrd_OrdenDeTrab_FK] FOREIGN KEY ([OrdenDeTrab_ID_OrdenDeTrab]) REFERENCES [dbo].[OrdenDeTrab] ([ID_OrdenDeTrab]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[DetalleOrd] WITH CHECK ADD CONSTRAINT [DetalleOrd_Servicio_FK] FOREIGN KEY ([Servicio_ID_Servicio]) REFERENCES [dbo].[Servicio] ([ID_Servicio]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[OrdenDeTrab] WITH CHECK ADD CONSTRAINT [OrdenDeTrab_Cliente_FK] FOREIGN KEY ([Cliente_ID_Cliente]) REFERENCES [dbo].[Cliente] ([ID_Cliente]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[OrdenDeTrab] WITH CHECK ADD CONSTRAINT [OrdenDeTrab_Insumo_FK] FOREIGN KEY ([Insumo_ID_Insumo]) REFERENCES [dbo].[Insumo] ([ID_Insumo]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[OrdenDeTrab] WITH CHECK ADD CONSTRAINT [OrdenDeTrab_Trabajador_FK] FOREIGN KEY ([Trabajador_ID_Trabajador]) REFERENCES [dbo].[Trabajador] ([ID_Trabajador]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Remolque] WITH CHECK ADD CONSTRAINT [Remolque_Cliente_FK] FOREIGN KEY ([Cliente_ID_Cliente]) REFERENCES [dbo].[Cliente] ([ID_Cliente]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[RolFunc] WITH CHECK ADD CONSTRAINT [RolFunc_Funcion_FK] FOREIGN KEY ([Funcion_ID_Funcion]) REFERENCES [dbo].[Funcion] ([ID_Funcion]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[RolFunc] WITH CHECK ADD CONSTRAINT [RolFunc_Rol_FK] FOREIGN KEY ([Rol_ID_Rol]) REFERENCES [dbo].[Rol] ([ID_Rol]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Semi] WITH CHECK ADD CONSTRAINT [Semi_Remolque_FK] FOREIGN KEY ([Remolque_ID_Remolque]) REFERENCES [dbo].[Remolque] ([ID_Remolque]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Servicio] WITH CHECK ADD CONSTRAINT [Servicio_Categoria_FK] FOREIGN KEY ([Categoria_ID_Categoria]) REFERENCES [dbo].[Categoria] ([ID_Categoria]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Stock] WITH CHECK ADD CONSTRAINT [Stock_Almacen_FK] FOREIGN KEY ([Almacen_ID_Almacen]) REFERENCES [dbo].[Almacen] ([ID_Almacen]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Stock] WITH CHECK ADD CONSTRAINT [Stock_Insumo_FK] FOREIGN KEY ([Insumo_ID_Insumo]) REFERENCES [dbo].[Insumo] ([ID_Insumo]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Trabajador] WITH CHECK ADD CONSTRAINT [Trabajador_Taller_FK] FOREIGN KEY ([Taller_ID_Taller]) REFERENCES [dbo].[Taller] ([ID_Taller]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Usuario] WITH CHECK ADD CONSTRAINT [Usuario_Rol_FK] FOREIGN KEY ([Rol_ID_Rol]) REFERENCES [dbo].[Rol] ([ID_Rol]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Usuario] WITH CHECK ADD CONSTRAINT [Usuario_Taller_FK] FOREIGN KEY ([Taller_ID_Taller]) REFERENCES [dbo].[Taller] ([ID_Taller]) ON DELETE NO ACTION ON UPDATE NO ACTION;

COMMIT TRANSACTION;

END TRY

BEGIN CATCH

    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

    THROW;

END CATCH;

GO
