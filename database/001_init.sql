/* ASISYA - SQL Server 2022. Ejecutar sobre la base AsisyaDb. */
IF DB_ID(N'AsisyaDb') IS NULL CREATE DATABASE AsisyaDb;
GO
USE AsisyaDb;
GO
IF OBJECT_ID(N'dbo.Providers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Providers
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Providers PRIMARY KEY,
        Name NVARCHAR(160) NOT NULL,
        AssistanceTypesJson NVARCHAR(MAX) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Providers_IsActive DEFAULT (1),
        IsAvailable BIT NOT NULL CONSTRAINT DF_Providers_IsAvailable DEFAULT (1),
        Latitude FLOAT NOT NULL,
        Longitude FLOAT NOT NULL,
        Rating FLOAT NOT NULL,
        Capacity INT NOT NULL,
        Version INT NOT NULL CONSTRAINT DF_Providers_Version DEFAULT (0),
        CONSTRAINT CK_Providers_Latitude CHECK (Latitude BETWEEN -90 AND 90),
        CONSTRAINT CK_Providers_Longitude CHECK (Longitude BETWEEN -180 AND 180),
        CONSTRAINT CK_Providers_Rating CHECK (Rating BETWEEN 0 AND 5),
        CONSTRAINT CK_Providers_Capacity CHECK (Capacity >= 0),
        CONSTRAINT CK_Providers_AssistanceTypesJson CHECK (ISJSON(AssistanceTypesJson) = 1)
    );
    CREATE INDEX IX_Providers_Eligibility ON dbo.Providers(IsActive, IsAvailable, Capacity);
END;
GO
/* INSERT idempotentes: pueden ejecutarse más de una vez sin duplicar datos. */
IF NOT EXISTS (SELECT 1 FROM dbo.Providers WHERE Id='11111111-1111-1111-1111-111111111111')
INSERT dbo.Providers(Id,Name,AssistanceTypesJson,IsActive,IsAvailable,Latitude,Longitude,Rating,Capacity)
VALUES('11111111-1111-1111-1111-111111111111',N'Grúas Norte',N'["grua"]',1,1,4.6800,-74.0500,4.8,5);
IF NOT EXISTS (SELECT 1 FROM dbo.Providers WHERE Id='22222222-2222-2222-2222-222222222222')
INSERT dbo.Providers(Id,Name,AssistanceTypesJson,IsActive,IsAvailable,Latitude,Longitude,Rating,Capacity)
VALUES('22222222-2222-2222-2222-222222222222',N'Asistencia Centro',N'["grua","bateria","cerrajeria"]',1,1,4.6500,-74.0800,4.5,3);
IF NOT EXISTS (SELECT 1 FROM dbo.Providers WHERE Id='33333333-3333-3333-3333-333333333333')
INSERT dbo.Providers(Id,Name,AssistanceTypesJson,IsActive,IsAvailable,Latitude,Longitude,Rating,Capacity)
VALUES('33333333-3333-3333-3333-333333333333',N'Servicio Sur',N'["bateria","cerrajeria"]',1,1,4.5900,-74.1200,4.2,2);
GO
/* SP: alta de proveedor. El JSON se valida antes de insertar. */
CREATE OR ALTER PROCEDURE dbo.usp_Provider_Insert
    @Id UNIQUEIDENTIFIER, @Name NVARCHAR(160), @AssistanceTypesJson NVARCHAR(MAX),
    @IsActive BIT, @IsAvailable BIT, @Latitude FLOAT, @Longitude FLOAT,
    @Rating FLOAT, @Capacity INT
AS
BEGIN
    SET NOCOUNT ON;
    IF ISJSON(@AssistanceTypesJson) <> 1 THROW 50001, 'AssistanceTypesJson debe ser un arreglo JSON válido.', 1;
    INSERT dbo.Providers(Id,Name,AssistanceTypesJson,IsActive,IsAvailable,Latitude,Longitude,Rating,Capacity,Version)
    VALUES(@Id,@Name,@AssistanceTypesJson,@IsActive,@IsAvailable,@Latitude,@Longitude,@Rating,@Capacity,0);
    SELECT * FROM dbo.Providers WHERE Id=@Id;
END;
GO
/* SP: consulta de proveedores elegibles. */
CREATE OR ALTER PROCEDURE dbo.usp_Providers_GetAvailable
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id,Name,AssistanceTypesJson,IsActive,IsAvailable,Latitude,Longitude,Rating,Capacity,Version
    FROM dbo.Providers WHERE IsActive=1 AND IsAvailable=1 AND Capacity>0;
END;
GO
/* SP: reserva atómica con control de concurrencia optimista. */
CREATE OR ALTER PROCEDURE dbo.usp_Provider_Reserve
    @Id UNIQUEIDENTIFIER, @ExpectedVersion INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Providers
       SET Capacity=Capacity-1, IsAvailable=CASE WHEN Capacity-1=0 THEN 0 ELSE IsAvailable END, Version=Version+1
     WHERE Id=@Id AND Version=@ExpectedVersion AND IsActive=1 AND IsAvailable=1 AND Capacity>0;
    IF @@ROWCOUNT=0 THROW 50002, 'Proveedor no disponible o versión desactualizada.', 1;
    SELECT * FROM dbo.Providers WHERE Id=@Id;
END;
GO
