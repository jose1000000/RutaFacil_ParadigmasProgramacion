/* =====================================================================
   RutaFácil Distribución - Script de base de datos (SQL Server)
   Es OPCIONAL: la aplicación crea y actualiza la base sola al iniciar.
   Sirve para ver / documentar el modelo entidad-relación desde SSMS.
   Si lo ejecuta primero, la aplicación solo cargará los datos de ejemplo.

   Estados:     1 = Pendiente, 2 = En proceso, 3 = Completada, 4 = Anulada
   Prioridades: 1 = Alta, 2 = Media, 3 = Baja
   ===================================================================== */

IF DB_ID(N'RutaFacilDB') IS NULL
    CREATE DATABASE RutaFacilDB;
GO

USE RutaFacilDB;
GO

IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clientes
    (
        Id       INT IDENTITY(1,1) NOT NULL,
        Nombre   NVARCHAR(100)     NOT NULL,
        Telefono NVARCHAR(20)      NOT NULL,
        CONSTRAINT PK_Clientes PRIMARY KEY (Id)
    );
    CREATE INDEX IX_Clientes_Nombre ON dbo.Clientes (Nombre);
END
GO

IF OBJECT_ID(N'dbo.Entregas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Entregas
    (
        Id               INT IDENTITY(1,1) NOT NULL,
        Descripcion      NVARCHAR(200)     NOT NULL,
        DireccionEntrega NVARCHAR(250)     NOT NULL,
        FechaRegistro    DATETIME2         NOT NULL,
        FechaEstimada    DATETIME2         NULL,
        FechaCompletada  DATETIME2         NULL,
        Estado           INT               NOT NULL,
        Prioridad        INT               NOT NULL,
        ClienteId        INT               NOT NULL,
        CONSTRAINT PK_Entregas PRIMARY KEY (Id),
        CONSTRAINT FK_Entregas_Clientes FOREIGN KEY (ClienteId) REFERENCES dbo.Clientes (Id),
        CONSTRAINT CK_Entregas_Estado CHECK (Estado IN (1, 2, 3, 4)),
        CONSTRAINT CK_Entregas_Prioridad CHECK (Prioridad IN (1, 2, 3))
    );
    CREATE INDEX IX_Entregas_Estado ON dbo.Entregas (Estado);
    CREATE INDEX IX_Entregas_ClienteId ON dbo.Entregas (ClienteId);
END
GO

/* Historial: registro, cambios de estado, anulaciones (la nota guarda el motivo) y ediciones */
IF OBJECT_ID(N'dbo.HistorialEstados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialEstados
    (
        Id             INT IDENTITY(1,1) NOT NULL,
        EntregaId      INT               NOT NULL,
        EstadoAnterior INT               NULL,       -- NULL cuando es el registro de la entrega
        EstadoNuevo    INT               NOT NULL,   -- igual al anterior cuando es una edición de datos
        Fecha          DATETIME2         NOT NULL,
        Nota           NVARCHAR(400)     NULL,
        CONSTRAINT PK_HistorialEstados PRIMARY KEY (Id),
        CONSTRAINT FK_HistorialEstados_Entregas_EntregaId FOREIGN KEY (EntregaId)
            REFERENCES dbo.Entregas (Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_HistorialEstados_EntregaId ON dbo.HistorialEstados (EntregaId);
END
GO
