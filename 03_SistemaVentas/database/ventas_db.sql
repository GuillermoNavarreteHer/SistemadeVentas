-- ============================================================
-- Base de Datos: VentasDB
-- Proyecto: Sistema de Ventas
-- Materia: Ingeniería de Software I
-- ============================================================

USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = 'VentasDB')
    DROP DATABASE VentasDB;
GO

CREATE DATABASE VentasDB;
GO

USE VentasDB;
GO

-- -------------------------------------------------------
-- Tabla: Clientes
-- -------------------------------------------------------
CREATE TABLE Clientes (
    ClienteID     INT IDENTITY(1,1) PRIMARY KEY,
    Nombre        NVARCHAR(100) NOT NULL,
    Correo        NVARCHAR(100) NULL,
    Telefono      NVARCHAR(15)  NULL,
    RFC           NVARCHAR(13)  NULL,
    FechaRegistro DATETIME      DEFAULT GETDATE()
);

-- -------------------------------------------------------
-- Tabla: Categorias de producto
-- -------------------------------------------------------
CREATE TABLE Categorias (
    CategoriaID INT IDENTITY(1,1) PRIMARY KEY,
    Nombre      NVARCHAR(50) NOT NULL
);

-- -------------------------------------------------------
-- Tabla: Productos
-- -------------------------------------------------------
CREATE TABLE Productos (
    ProductoID   INT IDENTITY(1,1) PRIMARY KEY,
    Codigo       NVARCHAR(20)  NOT NULL UNIQUE,
    Nombre       NVARCHAR(100) NOT NULL,
    CategoriaID  INT           NOT NULL REFERENCES Categorias(CategoriaID),
    Precio       DECIMAL(10,2) NOT NULL,
    Stock        INT           NOT NULL DEFAULT 0,
    Activo       BIT           NOT NULL DEFAULT 1
);

-- -------------------------------------------------------
-- Tabla: Ventas (encabezado)
-- -------------------------------------------------------
CREATE TABLE Ventas (
    VentaID       INT IDENTITY(1,1) PRIMARY KEY,
    ClienteID     INT           NULL REFERENCES Clientes(ClienteID),
    Folio         NVARCHAR(10)  NOT NULL UNIQUE,
    Subtotal      DECIMAL(10,2) NOT NULL,
    IVA           DECIMAL(10,2) NOT NULL,
    Total         DECIMAL(10,2) NOT NULL,
    Estado        NVARCHAR(10)  NOT NULL DEFAULT 'ACTIVA' CHECK (Estado IN ('ACTIVA','CANCELADA')),
    FechaVenta    DATETIME      DEFAULT GETDATE()
);

-- -------------------------------------------------------
-- Tabla: Detalle de Venta
-- -------------------------------------------------------
CREATE TABLE DetalleVenta (
    DetalleID    INT IDENTITY(1,1) PRIMARY KEY,
    VentaID      INT           NOT NULL REFERENCES Ventas(VentaID),
    ProductoID   INT           NOT NULL REFERENCES Productos(ProductoID),
    Cantidad     INT           NOT NULL,
    PrecioUnitario DECIMAL(10,2) NOT NULL,
    Subtotal     DECIMAL(10,2) NOT NULL
);
GO

-- -------------------------------------------------------
-- Procedimiento: Registrar venta completa (con transacción)
-- -------------------------------------------------------
CREATE PROCEDURE sp_RegistrarVenta
    @ClienteID INT,
    @Folio     NVARCHAR(10),
    @Subtotal  DECIMAL(10,2),
    @IVA       DECIMAL(10,2),
    @Total     DECIMAL(10,2),
    @Detalles  NVARCHAR(MAX) -- JSON: [{ProductoID, Cantidad, PrecioUnitario}]
AS
BEGIN
    BEGIN TRANSACTION;
    BEGIN TRY
        -- Insertar encabezado
        INSERT INTO Ventas (ClienteID, Folio, Subtotal, IVA, Total)
        VALUES (NULLIF(@ClienteID,0), @Folio, @Subtotal, @IVA, @Total);

        DECLARE @VentaID INT = SCOPE_IDENTITY();

        -- Insertar detalles desde JSON
        INSERT INTO DetalleVenta (VentaID, ProductoID, Cantidad, PrecioUnitario, Subtotal)
        SELECT @VentaID,
               ProductoID,
               Cantidad,
               PrecioUnitario,
               Cantidad * PrecioUnitario
        FROM OPENJSON(@Detalles)
        WITH (
            ProductoID     INT           '$.ProductoID',
            Cantidad       INT           '$.Cantidad',
            PrecioUnitario DECIMAL(10,2) '$.PrecioUnitario'
        );

        -- Descontar stock
        UPDATE p
        SET p.Stock = p.Stock - d.Cantidad
        FROM Productos p
        INNER JOIN (
            SELECT ProductoID, Cantidad
            FROM OPENJSON(@Detalles)
            WITH (ProductoID INT '$.ProductoID', Cantidad INT '$.Cantidad')
        ) d ON p.ProductoID = d.ProductoID;

        COMMIT TRANSACTION;
        SELECT @VentaID AS VentaID;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- -------------------------------------------------------
-- Procedimiento: Cancelar venta (restaura stock)
-- -------------------------------------------------------
CREATE PROCEDURE sp_CancelarVenta
    @VentaID INT
AS
BEGIN
    BEGIN TRANSACTION;
    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM Ventas WHERE VentaID = @VentaID AND Estado = 'ACTIVA')
            THROW 50001, 'Venta no encontrada o ya cancelada.', 1;

        -- Restaurar stock
        UPDATE p
        SET p.Stock = p.Stock + dv.Cantidad
        FROM Productos p
        INNER JOIN DetalleVenta dv ON p.ProductoID = dv.ProductoID
        WHERE dv.VentaID = @VentaID;

        -- Cancelar venta
        UPDATE Ventas SET Estado = 'CANCELADA' WHERE VentaID = @VentaID;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- -------------------------------------------------------
-- Procedimiento: Reporte de ventas por período
-- -------------------------------------------------------
CREATE PROCEDURE sp_ReporteVentas
    @FechaInicio DATETIME,
    @FechaFin    DATETIME
AS
BEGIN
    SELECT v.Folio, ISNULL(c.Nombre,'Público General') AS Cliente,
           v.Subtotal, v.IVA, v.Total, v.Estado, v.FechaVenta
    FROM Ventas v
    LEFT JOIN Clientes c ON v.ClienteID = c.ClienteID
    WHERE v.FechaVenta BETWEEN @FechaInicio AND @FechaFin
    ORDER BY v.FechaVenta DESC;
END
GO

-- -------------------------------------------------------
-- Datos de prueba
-- -------------------------------------------------------
INSERT INTO Categorias (Nombre) VALUES ('Electrónica'), ('Ropa'), ('Alimentos');

INSERT INTO Clientes (Nombre, Correo, Telefono) VALUES
('Juan Hernández', 'juan@email.com', '5512345678'),
('Ana Torres',     'ana@email.com',  '5598765432');

INSERT INTO Productos (Codigo, Nombre, CategoriaID, Precio, Stock) VALUES
('ELEC-001', 'Auriculares Bluetooth', 1, 299.00, 30),
('ELEC-002', 'Cargador Rápido 20W',   1,  89.00, 50),
('ROPA-001', 'Playera Algodón M',     2, 149.00, 20),
('ALIM-001', 'Café Molido 500g',      3,  75.00, 40);

PRINT 'Base de datos VentasDB creada exitosamente.';
