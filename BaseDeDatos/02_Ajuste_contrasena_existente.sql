-- TALLER RIOS: ampliar el campo existente para guardar hashes de contraseñas.
-- Conserva los registros, el nombre de la columna y sus relaciones.
USE [TALLER_RIOS];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    THROW 50001, N'No se encontró la tabla Usuario.', 1;
IF COL_LENGTH(N'dbo.Usuario', N'Contraseña') IS NULL
    THROW 50002, N'No se encontró la columna Contraseña.', 1;
IF COL_LENGTH(N'dbo.Usuario', N'Contraseña') < 256
    ALTER TABLE dbo.Usuario ALTER COLUMN [Contraseña] VARCHAR(256) NOT NULL;
COMMIT;
GO
SELECT c.name AS Columna, c.max_length AS Longitud
FROM sys.columns c
WHERE c.object_id=OBJECT_ID(N'dbo.Usuario') AND c.name=N'Contraseña';
