-- ============================================================
-- Dedicated EXTERNAL test database for SQL Explorer / Resource
-- Discovery end-to-end validation. Completely separate from the
-- portal's own EnterpriseDeveloperPortalDb.
-- ============================================================

IF DB_ID('EnterpriseDeveloperPortal_ExplorerTestDb') IS NULL
BEGIN
	CREATE DATABASE EnterpriseDeveloperPortal_ExplorerTestDb;
END
GO

USE EnterpriseDeveloperPortal_ExplorerTestDb;
GO

-- ── Tables ──────────────────────────────────────────────────

IF OBJECT_ID('dbo.OrderItems', 'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.Products', 'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID('dbo.Customers', 'U') IS NOT NULL DROP TABLE dbo.Customers;
GO

CREATE TABLE dbo.Customers
(
	Id        INT IDENTITY(1,1) PRIMARY KEY,
	Name      NVARCHAR(200) NOT NULL,
	Email     NVARCHAR(256) NOT NULL,
	Phone     NVARCHAR(50)  NULL,
	IsActive  BIT NOT NULL DEFAULT (1),
	CreatedAt DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME())
);
GO
CREATE INDEX IX_Customers_Email ON dbo.Customers(Email);
CREATE INDEX IX_Customers_IsActive ON dbo.Customers(IsActive);
GO

CREATE TABLE dbo.Products
(
	Id            INT IDENTITY(1,1) PRIMARY KEY,
	Name          NVARCHAR(200) NOT NULL,
	Price         DECIMAL(10,2) NOT NULL,
	StockQuantity INT NOT NULL DEFAULT (0),
	IsActive      BIT NOT NULL DEFAULT (1)
);
GO
CREATE INDEX IX_Products_IsActive ON dbo.Products(IsActive);
GO

CREATE TABLE dbo.Orders
(
	Id          INT IDENTITY(1,1) PRIMARY KEY,
	CustomerId  INT NOT NULL,
	OrderDate   DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
	TotalAmount DECIMAL(12,2) NOT NULL DEFAULT (0),
	Status      NVARCHAR(50) NOT NULL DEFAULT (N'Pending'),
	CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
);
GO
CREATE INDEX IX_Orders_CustomerId ON dbo.Orders(CustomerId);
CREATE INDEX IX_Orders_Status ON dbo.Orders(Status);
GO

CREATE TABLE dbo.OrderItems
(
	Id        INT IDENTITY(1,1) PRIMARY KEY,
	OrderId   INT NOT NULL,
	ProductId INT NOT NULL,
	Quantity  INT NOT NULL,
	UnitPrice DECIMAL(10,2) NOT NULL,
	CONSTRAINT FK_OrderItems_Orders   FOREIGN KEY (OrderId)   REFERENCES dbo.Orders(Id),
	CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO
CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems(ProductId);
GO

-- ── Seed data ───────────────────────────────────────────────

INSERT INTO dbo.Customers (Name, Email, Phone, IsActive) VALUES
(N'Alice Johnson', N'alice.johnson@example.com', N'555-0101', 1),
(N'Bob Smith',     N'bob.smith@example.com',     N'555-0102', 1),
(N'Carol White',   N'carol.white@example.com',   N'555-0103', 1),
(N'David Brown',   N'david.brown@example.com',   N'555-0104', 0),
(N'Eve Davis',     N'eve.davis@example.com',     N'555-0105', 1),
(N'Frank Miller',  N'frank.miller@example.com',  N'555-0106', 1),
(N'Grace Wilson',  N'grace.wilson@example.com',  N'555-0107', 1),
(N'Henry Moore',   N'henry.moore@example.com',   N'555-0108', 0),
(N'Ivy Taylor',    N'ivy.taylor@example.com',     N'555-0109', 1),
(N'Jack Anderson', N'jack.anderson@example.com',  N'555-0110', 1);
GO

INSERT INTO dbo.Products (Name, Price, StockQuantity, IsActive) VALUES
(N'Widget A', 9.99, 500, 1),
(N'Widget B', 14.99, 300, 1),
(N'Gadget C', 24.99, 150, 1),
(N'Gadget D', 34.99, 80,  1),
(N'Gizmo E',  49.99, 40,  1),
(N'Gizmo F',  59.99, 20,  0),
(N'Tool G',   19.99, 200, 1),
(N'Tool H',   29.99, 100, 1),
(N'Kit I',    99.99, 10,  1),
(N'Kit J',    149.99, 5, 1);
GO

INSERT INTO dbo.Orders (CustomerId, OrderDate, TotalAmount, Status) VALUES
(1, DATEADD(DAY, -20, SYSUTCDATETIME()), 44.98, N'Completed'),
(2, DATEADD(DAY, -18, SYSUTCDATETIME()), 24.99, N'Completed'),
(1, DATEADD(DAY, -15, SYSUTCDATETIME()), 99.99, N'Completed'),
(3, DATEADD(DAY, -12, SYSUTCDATETIME()), 59.98, N'Shipped'),
(4, DATEADD(DAY, -10, SYSUTCDATETIME()), 149.99, N'Pending'),
(5, DATEADD(DAY, -8,  SYSUTCDATETIME()), 19.99, N'Completed'),
(6, DATEADD(DAY, -6,  SYSUTCDATETIME()), 84.97, N'Shipped'),
(2, DATEADD(DAY, -4,  SYSUTCDATETIME()), 34.99, N'Pending'),
(7, DATEADD(DAY, -2,  SYSUTCDATETIME()), 9.99,  N'Completed'),
(8, DATEADD(DAY, -1,  SYSUTCDATETIME()), 29.99, N'Pending');
GO

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 2, 9.99), (1, 2, 1, 14.99) /* wait fix below */;
GO
-- correct OrderItems to match TotalAmount roughly (not enforced by FK/constraint, informational only)
DELETE FROM dbo.OrderItems;
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 2, 9.99),
(1, 3, 1, 24.99),
(2, 3, 1, 24.99),
(3, 9, 1, 99.99),
(4, 7, 3, 19.99),
(5, 10, 1, 149.99),
(6, 7, 1, 19.99),
(7, 1, 1, 9.99), (7, 3, 1, 24.99), (7, 7, 2, 19.99),
(8, 4, 1, 34.99),
(9, 1, 1, 9.99),
(10, 8, 1, 29.99);
GO

-- ── View ────────────────────────────────────────────────────

IF OBJECT_ID('dbo.vw_OrderSummary', 'V') IS NOT NULL DROP VIEW dbo.vw_OrderSummary;
GO
CREATE VIEW dbo.vw_OrderSummary AS
SELECT
	o.Id            AS OrderId,
	c.Name          AS CustomerName,
	o.OrderDate,
	o.Status,
	o.TotalAmount,
	COUNT(oi.Id)    AS ItemCount,
	SUM(oi.Quantity) AS TotalQuantity
FROM dbo.Orders o
JOIN dbo.Customers c ON c.Id = o.CustomerId
LEFT JOIN dbo.OrderItems oi ON oi.OrderId = o.Id
GROUP BY o.Id, c.Name, o.OrderDate, o.Status, o.TotalAmount;
GO

PRINT 'ExplorerTestDb setup complete.';
