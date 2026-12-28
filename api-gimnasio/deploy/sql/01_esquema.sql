-- Esquema de la bitácora de administración del gimnasio (SQL Server).
-- Ejecutar en la base Gimnasio antes de la API con DB_PROVIDER=sqlserver:
--   sqlcmd -S <host>,1433 -U <usuario> -P <password> -d Gimnasio -i deploy/sql/01_esquema.sql

IF OBJECT_ID(N'dbo.Bitacora', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bitacora (
        id_bitacora  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bitacora PRIMARY KEY,
        usuario      NVARCHAR(120) NOT NULL,
        modulo       NVARCHAR(60)  NOT NULL,
        operacion    NVARCHAR(40)  NOT NULL,
        entidad      NVARCHAR(80)  NOT NULL,
        entidad_id   NVARCHAR(80)  NULL,
        descripcion  NVARCHAR(500) NOT NULL,
        detalle      NVARCHAR(MAX) NULL,
        fecha_utc    DATETIME2(7)  NOT NULL CONSTRAINT DF_Bitacora_Fecha DEFAULT (SYSUTCDATETIME()),
        ruta         NVARCHAR(200) NULL,
        archivado    BIT           NOT NULL CONSTRAINT DF_Bitacora_Archivado DEFAULT (0)
    );

    CREATE INDEX IX_Bitacora_FechaUtc ON dbo.Bitacora (fecha_utc DESC);
    CREATE INDEX IX_Bitacora_Usuario ON dbo.Bitacora (usuario);
    CREATE INDEX IX_Bitacora_Modulo ON dbo.Bitacora (modulo);
    CREATE INDEX IX_Bitacora_Entidad ON dbo.Bitacora (entidad, entidad_id);
END;
GO
