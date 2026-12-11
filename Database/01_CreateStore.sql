IF DB_ID(N'DuanNetDb') IS NULL CREATE DATABASE DuanNetDb;
GO
USE DuanNetDb;
GO

IF OBJECT_ID(N'dbo.StaffUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StaffUsers
    (
        StaffUserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StaffUsers PRIMARY KEY,
        UserName NVARCHAR(60) NOT NULL,
        FullName NVARCHAR(120) NOT NULL,
        PasswordHash NVARCHAR(500) NOT NULL,
        Role NVARCHAR(20) NOT NULL CONSTRAINT CK_StaffUsers_Role CHECK (Role IN (N'Admin', N'Staff')),
        ApprovalStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_StaffUsers_ApprovalStatus DEFAULT (N'Approved') CONSTRAINT CK_StaffUsers_ApprovalStatus CHECK (ApprovalStatus IN (N'Pending', N'Approved', N'Rejected')),
        IsActive BIT NOT NULL CONSTRAINT DF_StaffUsers_IsActive DEFAULT (1),
        MustChangePassword BIT NOT NULL CONSTRAINT DF_StaffUsers_MustChangePassword DEFAULT (0),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_StaffUsers_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
    CREATE UNIQUE INDEX UX_StaffUsers_UserName ON dbo.StaffUsers(UserName);
END;
GO
IF COL_LENGTH(N'dbo.StaffUsers', N'ApprovalStatus') IS NULL
    ALTER TABLE dbo.StaffUsers ADD ApprovalStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_StaffUsers_ApprovalStatus DEFAULT (N'Approved') WITH VALUES;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StaffUsers_ApprovalStatus')
    ALTER TABLE dbo.StaffUsers ADD CONSTRAINT CK_StaffUsers_ApprovalStatus CHECK (ApprovalStatus IN (N'Pending', N'Approved', N'Rejected'));
IF COL_LENGTH(N'dbo.StaffUsers', N'Phone') IS NULL ALTER TABLE dbo.StaffUsers ADD Phone NVARCHAR(30) NULL;
IF COL_LENGTH(N'dbo.StaffUsers', N'Email') IS NULL ALTER TABLE dbo.StaffUsers ADD Email NVARCHAR(254) NULL;
IF COL_LENGTH(N'dbo.StaffUsers', N'Address') IS NULL ALTER TABLE dbo.StaffUsers ADD Address NVARCHAR(250) NULL;
IF COL_LENGTH(N'dbo.StaffUsers', N'MustChangePassword') IS NULL
    ALTER TABLE dbo.StaffUsers ADD MustChangePassword BIT NOT NULL CONSTRAINT DF_StaffUsers_MustChangePassword DEFAULT (0) WITH VALUES;
GO
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.StaffUsers') AND name = N'UX_StaffUsers_Email')
    CREATE UNIQUE INDEX UX_StaffUsers_Email ON dbo.StaffUsers(Email) WHERE Email IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens
    (
        PasswordResetTokenId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordResetTokens PRIMARY KEY,
        StaffUserId INT NOT NULL,
        TokenHash NVARCHAR(64) NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        UsedAt DATETIME2 NULL,
        AttemptCount INT NOT NULL CONSTRAINT DF_PasswordResetTokens_AttemptCount DEFAULT (0),
        CONSTRAINT FK_PasswordResetTokens_StaffUsers FOREIGN KEY (StaffUserId) REFERENCES dbo.StaffUsers(StaffUserId) ON DELETE CASCADE
    );
    CREATE INDEX IX_PasswordResetTokens_StaffUserId_ExpiresAt ON dbo.PasswordResetTokens(StaffUserId, ExpiresAt);
END;
GO

IF OBJECT_ID(N'dbo.SalesShifts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesShifts
    (
        ShiftId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SalesShifts PRIMARY KEY,
        StaffUserId INT NOT NULL,
        StartedAt DATETIME2 NOT NULL,
        OpeningCash DECIMAL(18,2) NOT NULL,
        ExpectedCashAtClose DECIMAL(18,2) NULL,
        CountedCash DECIMAL(18,2) NULL,
        ClosedAt DATETIME2 NULL,
        ClosingNote NVARCHAR(300) NULL,
        CONSTRAINT CK_SalesShifts_Cash CHECK
            (OpeningCash >= 0 AND (ExpectedCashAtClose IS NULL OR ExpectedCashAtClose >= 0) AND (CountedCash IS NULL OR CountedCash >= 0)),
        CONSTRAINT FK_SalesShifts_StaffUsers FOREIGN KEY (StaffUserId) REFERENCES dbo.StaffUsers(StaffUserId)
    );
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SalesShifts') AND name = N'UX_SalesShifts_StaffUserId_Open')
    CREATE UNIQUE INDEX UX_SalesShifts_StaffUserId_Open ON dbo.SalesShifts(StaffUserId) WHERE ClosedAt IS NULL;
GO

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        Name NVARCHAR(80) NOT NULL,
        Description NVARCHAR(300) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT (1)
    );
    CREATE UNIQUE INDEX UX_Categories_Name ON dbo.Categories(Name);
END;
GO

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        ProductId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
        CategoryId INT NOT NULL,
        Name NVARCHAR(140) NOT NULL,
        Description NVARCHAR(500) NULL,
        Price DECIMAL(18,2) NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
        ImageUrl NVARCHAR(500) NULL,
        IsAvailable BIT NOT NULL CONSTRAINT DF_Products_IsAvailable DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId)
    );
    CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);
END;
GO

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        OrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        OrderCode NVARCHAR(32) NOT NULL,
        CustomerName NVARCHAR(120) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        Note NVARCHAR(500) NULL,
        CancellationReason NVARCHAR(300) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (N'Pending') CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Completed', N'Cancelled')),
        Total DECIMAL(18,2) NOT NULL CONSTRAINT CK_Orders_Total CHECK (Total >= 0),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSUTCDATETIME()),
        StaffUserId INT NULL,
        CONSTRAINT FK_Orders_StaffUsers FOREIGN KEY (StaffUserId) REFERENCES dbo.StaffUsers(StaffUserId) ON DELETE SET NULL
    );
    CREATE UNIQUE INDEX UX_Orders_OrderCode ON dbo.Orders(OrderCode);
    CREATE INDEX IX_Orders_CreatedAt ON dbo.Orders(CreatedAt DESC);
    CREATE INDEX IX_Orders_Status ON dbo.Orders(Status);
END;
GO
IF COL_LENGTH(N'dbo.Orders', N'CancellationReason') IS NULL ALTER TABLE dbo.Orders ADD CancellationReason NVARCHAR(300) NULL;
IF COL_LENGTH(N'dbo.Orders', N'CancelledByStaffUserId') IS NULL ALTER TABLE dbo.Orders ADD CancelledByStaffUserId INT NULL;
IF COL_LENGTH(N'dbo.Orders', N'CancelledAt') IS NULL ALTER TABLE dbo.Orders ADD CancelledAt DATETIME2 NULL;
IF COL_LENGTH(N'dbo.Orders', N'CompletedAt') IS NULL ALTER TABLE dbo.Orders ADD CompletedAt DATETIME2 NULL;
IF COL_LENGTH(N'dbo.Orders', N'FulfillmentType') IS NULL ALTER TABLE dbo.Orders ADD FulfillmentType NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_FulfillmentType DEFAULT (N'Pickup') WITH VALUES;
IF COL_LENGTH(N'dbo.Orders', N'DeliveryAddress') IS NULL ALTER TABLE dbo.Orders ADD DeliveryAddress NVARCHAR(300) NULL;
IF COL_LENGTH(N'dbo.Orders', N'City') IS NULL ALTER TABLE dbo.Orders ADD City NVARCHAR(100) NULL;
IF COL_LENGTH(N'dbo.Orders', N'TableNumber') IS NULL ALTER TABLE dbo.Orders ADD TableNumber INT NULL;
IF COL_LENGTH(N'dbo.Orders', N'PaymentMethod') IS NULL ALTER TABLE dbo.Orders ADD PaymentMethod NVARCHAR(30) NOT NULL CONSTRAINT DF_Orders_PaymentMethod DEFAULT (N'Cash') WITH VALUES;
IF COL_LENGTH(N'dbo.Orders', N'PaymentStatus') IS NULL ALTER TABLE dbo.Orders ADD PaymentStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT (N'Unpaid') WITH VALUES;
IF COL_LENGTH(N'dbo.Orders', N'TransferMemo') IS NULL ALTER TABLE dbo.Orders ADD TransferMemo NVARCHAR(50) NULL;
IF COL_LENGTH(N'dbo.Orders', N'ShiftId') IS NULL ALTER TABLE dbo.Orders ADD ShiftId INT NULL;
IF COL_LENGTH(N'dbo.Orders', N'ShippingProvider') IS NULL ALTER TABLE dbo.Orders ADD ShippingProvider NVARCHAR(50) NULL;
IF COL_LENGTH(N'dbo.Orders', N'TrackingNumber') IS NULL ALTER TABLE dbo.Orders ADD TrackingNumber NVARCHAR(100) NULL;
IF COL_LENGTH(N'dbo.Orders', N'ShippingFee') IS NULL ALTER TABLE dbo.Orders ADD ShippingFee DECIMAL(18,2) NULL;
IF COL_LENGTH(N'dbo.Orders', N'DeliveryStatus') IS NULL ALTER TABLE dbo.Orders ADD DeliveryStatus INT NULL;
IF COL_LENGTH(N'dbo.Orders', N'ShippingFailureReason') IS NULL ALTER TABLE dbo.Orders ADD ShippingFailureReason NVARCHAR(500) NULL;
IF COL_LENGTH(N'dbo.Orders', N'ShippingCreationStartedAt') IS NULL ALTER TABLE dbo.Orders ADD ShippingCreationStartedAt DATETIME2 NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_TableNumber')
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_TableNumber CHECK (TableNumber IS NULL OR TableNumber BETWEEN 1 AND 100);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_PaymentMethod')
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_PaymentMethod CHECK (PaymentMethod IN (N'Cash', N'BankTransfer'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_PaymentStatus')
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_PaymentStatus CHECK (PaymentStatus IN (N'Unpaid', N'Paid'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_FulfillmentType')
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_FulfillmentType CHECK (FulfillmentType IN (N'Pickup', N'DineIn', N'Delivery'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_DeliveryStatus')
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_DeliveryStatus CHECK (DeliveryStatus IS NULL OR DeliveryStatus BETWEEN 0 AND 6);
IF EXISTS (SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.Orders')
      AND name = N'FK_Orders_CancelledByStaffUsers'
      AND delete_referential_action_desc <> N'NO_ACTION')
    ALTER TABLE dbo.Orders DROP CONSTRAINT FK_Orders_CancelledByStaffUsers;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.Orders')
      AND name = N'FK_Orders_CancelledByStaffUsers')
    ALTER TABLE dbo.Orders ADD CONSTRAINT FK_Orders_CancelledByStaffUsers FOREIGN KEY (CancelledByStaffUserId) REFERENCES dbo.StaffUsers(StaffUserId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.Orders')
      AND name = N'FK_Orders_SalesShifts')
    ALTER TABLE dbo.Orders ADD CONSTRAINT FK_Orders_SalesShifts FOREIGN KEY (ShiftId) REFERENCES dbo.SalesShifts(ShiftId) ON DELETE SET NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Orders') AND name = N'IX_Orders_ShiftId')
    CREATE INDEX IX_Orders_ShiftId ON dbo.Orders(ShiftId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Orders') AND name = N'UX_Orders_TrackingNumber')
    CREATE UNIQUE INDEX UX_Orders_TrackingNumber ON dbo.Orders(TrackingNumber) WHERE TrackingNumber IS NOT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_Price')
    ALTER TABLE dbo.Products DROP CONSTRAINT CK_Products_Price;
ALTER TABLE dbo.Products ADD CONSTRAINT CK_Products_Price CHECK (Price > 0);
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems
    (
        OrderItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
        OrderId INT NOT NULL,
        ProductId INT NOT NULL,
        ProductName NVARCHAR(140) NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),
        Quantity INT NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
        LineTotal DECIMAL(18,2) NOT NULL CONSTRAINT CK_OrderItems_LineTotal CHECK (LineTotal >= 0),
        CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
        CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId)
    );
    CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
END;
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OrderItems_UnitPrice')
    ALTER TABLE dbo.OrderItems DROP CONSTRAINT CK_OrderItems_UnitPrice;
ALTER TABLE dbo.OrderItems ADD CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice > 0);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
BEGIN
    INSERT INTO dbo.Categories(Name, Description) VALUES
        (N'Cà phê', N'Cà phê pha máy và pha phin'),
        (N'Trà', N'Trà trái cây và trà sữa'),
        (N'Bánh ngọt', N'Bánh dùng kèm đồ uống');
END;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Products)
BEGIN
    INSERT INTO dbo.Products(CategoryId, Name, Description, Price)
    SELECT c.CategoryId, p.Name, p.Description, p.Price
    FROM (VALUES
        (N'Cà phê', N'Bạc xỉu', N'Cà phê sữa dịu nhẹ, nhiều sữa tươi.', 39000),
        (N'Cà phê', N'Cà phê sữa đá', N'Cà phê đậm vị cùng sữa đặc.', 35000),
        (N'Cà phê', N'Latte', N'Espresso cân bằng với sữa tươi.', 49000),
        (N'Trà', N'Trà đào cam sả', N'Trà đào thơm mát, thêm cam và sả.', 45000),
        (N'Trà', N'Trà vải hoa hồng', N'Trà nhẹ vị hoa hồng và vải tươi.', 47000),
        (N'Bánh ngọt', N'Bánh sừng bò', N'Bánh nướng bơ giòn thơm.', 32000),
        (N'Bánh ngọt', N'Tiramisu', N'Bánh kem cà phê mềm mịn.', 55000)
    ) AS p(CategoryName, Name, Description, Price)
    INNER JOIN dbo.Categories c ON c.Name = p.CategoryName;
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Đồ ăn nhẹ')
    INSERT INTO dbo.Categories(Name, Description) VALUES (N'Đồ ăn nhẹ', N'Món ăn nhẹ dùng cùng cà phê và trà.');
GO

INSERT INTO dbo.Products(CategoryId, Name, Description, Price)
SELECT c.CategoryId, p.Name, p.Description, p.Price
FROM (VALUES
    (N'Đồ ăn nhẹ', N'Bánh mì que pate', N'Bánh mì giòn với pate thơm và rau thơm.', 22000),
    (N'Đồ ăn nhẹ', N'Bánh mì gà xé', N'Gà xé, sốt nhà làm và rau tươi.', 32000),
    (N'Đồ ăn nhẹ', N'Khoai tây chiên', N'Khoai tây chiên giòn, dùng kèm tương cà.', 29000),
    (N'Đồ ăn nhẹ', N'Khoai lang kén', N'Khoai lang bọc lớp vỏ giòn thơm.', 32000),
    (N'Đồ ăn nhẹ', N'Gà viên chiên', N'Gà viên chiên vàng, phần ăn nhẹ.', 35000),
    (N'Đồ ăn nhẹ', N'Phô mai que', N'Phô mai kéo sợi trong lớp vỏ giòn.', 35000),
    (N'Đồ ăn nhẹ', N'Xúc xích nướng', N'Xúc xích nướng nóng, thơm nhẹ.', 25000),
    (N'Đồ ăn nhẹ', N'Bánh tráng trộn', N'Bánh tráng trộn sa tế, xoài và rau thơm.', 30000),
    (N'Đồ ăn nhẹ', N'Salad gà', N'Rau xanh tươi, ức gà và sốt mè rang.', 45000),
    (N'Đồ ăn nhẹ', N'Mì Ý sốt bò bằm', N'Mì Ý sốt cà chua bò bằm.', 59000),
    (N'Đồ ăn nhẹ', N'Cơm gà xối mỡ', N'Cơm nóng ăn kèm gà giòn và dưa góp.', 55000),
    (N'Đồ ăn nhẹ', N'Bánh pancake mật ong', N'Pancake mềm dùng cùng mật ong.', 39000)
) AS p(CategoryName, Name, Description, Price)
INNER JOIN dbo.Categories c ON c.Name = N'Đồ ăn nhẹ'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Products old WHERE old.Name = p.Name);
GO

-- Add 50 menu products and their categories; this section is safe to rerun.
INSERT INTO dbo.Categories(Name, Description)
SELECT c.Name, c.Description
FROM (VALUES
    (N'Nước ép', N'Nước ép trái cây tươi.'),
    (N'Sinh tố', N'Sinh tố trái cây xay cùng sữa.'),
    (N'Món chính', N'Cơm, bún, phở và các món no.'),
    (N'Đồ ăn nhẹ', N'Món ăn vặt và món ăn nhanh.')
) AS c(Name, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories existing WHERE existing.Name = c.Name);
GO

INSERT INTO dbo.Products(CategoryId, Name, Description, Price)
SELECT c.CategoryId, p.Name, p.Description, p.Price
FROM (VALUES
    (N'Cà phê', N'Cà phê đen đá', N'Cà phê rang xay đậm vị, dùng cùng đá.', 25000),
    (N'Cà phê', N'Cà phê đen nóng', N'Cà phê rang xay pha nóng.', 25000),
    (N'Cà phê', N'Cà phê muối', N'Cà phê sữa béo nhẹ với lớp kem muối.', 39000),
    (N'Cà phê', N'Cà phê dừa', N'Cà phê thơm béo kết hợp cùng cốt dừa.', 45000),
    (N'Cà phê', N'Americano', N'Espresso pha loãng, vị cà phê thanh.', 39000),
    (N'Cà phê', N'Cappuccino', N'Espresso với sữa nóng và lớp bọt sữa mịn.', 49000),
    (N'Cà phê', N'Mocha', N'Espresso hòa quyện cùng chocolate và sữa.', 55000),
    (N'Cà phê', N'Caramel macchiato', N'Espresso, sữa tươi và caramel thơm ngọt.', 59000),
    (N'Cà phê', N'Espresso tonic', N'Espresso kết hợp tonic mát lạnh.', 49000),
    (N'Trà', N'Trà chanh mật ong', N'Trà chanh thanh mát pha cùng mật ong.', 35000),
    (N'Trà', N'Trà tắc xí muội', N'Trà tắc chua ngọt cùng xí muội.', 35000),
    (N'Trà', N'Trà vải', N'Trà trái cây thơm nhẹ với vải tươi.', 45000),
    (N'Trà', N'Trà dâu tây', N'Trà mát lạnh pha cùng dâu tây.', 45000),
    (N'Trà', N'Trà mãng cầu', N'Trà trái cây chua ngọt với mãng cầu.', 49000),
    (N'Trà', N'Trà sữa truyền thống', N'Trà sữa béo thơm, vị trà dịu nhẹ.', 39000),
    (N'Trà', N'Trà sữa trân châu đường đen', N'Trà sữa dùng kèm trân châu đường đen.', 49000),
    (N'Trà', N'Trà sữa matcha', N'Trà xanh matcha hòa cùng sữa tươi.', 49000),
    (N'Nước ép', N'Nước cam tươi', N'Cam tươi vắt nguyên chất.', 45000),
    (N'Nước ép', N'Nước ép dưa hấu', N'Dưa hấu tươi ép mát lạnh.', 39000),
    (N'Nước ép', N'Nước ép ổi', N'Ổi tươi ép nguyên chất.', 39000),
    (N'Nước ép', N'Nước ép thơm', N'Dứa tươi ép có vị chua ngọt tự nhiên.', 39000),
    (N'Sinh tố', N'Sinh tố bơ', N'Bơ xay mịn cùng sữa tươi.', 49000),
    (N'Sinh tố', N'Sinh tố xoài', N'Xoài chín xay cùng sữa.', 45000),
    (N'Sinh tố', N'Sinh tố dâu', N'Dâu tây xay mịn, vị chua ngọt.', 49000),
    (N'Sinh tố', N'Sinh tố chuối cacao', N'Chuối xay cùng sữa và cacao.', 45000),
    (N'Món chính', N'Phở bò tái', N'Phở bò với bánh phở mềm và nước dùng thơm.', 65000),
    (N'Món chính', N'Phở gà', N'Phở gà với nước dùng thanh và thịt gà mềm.', 59000),
    (N'Món chính', N'Bún bò Huế', N'Bún bò vị sả ớt cùng nước dùng đậm đà.', 65000),
    (N'Món chính', N'Bún thịt nướng', N'Bún tươi ăn cùng thịt nướng và rau sống.', 55000),
    (N'Món chính', N'Cơm tấm sườn bì chả', N'Cơm tấm dùng kèm sườn nướng, bì và chả.', 59000),
    (N'Món chính', N'Cơm chiên hải sản', N'Cơm chiên với tôm, mực và rau củ.', 59000),
    (N'Món chính', N'Cơm chiên trứng', N'Cơm chiên trứng đơn giản, thơm nóng.', 39000),
    (N'Món chính', N'Mì xào bò', N'Mì xào cùng thịt bò và rau củ.', 55000),
    (N'Món chính', N'Mì xào hải sản', N'Mì xào cùng tôm, mực và rau củ.', 59000),
    (N'Món chính', N'Hủ tiếu Nam Vang', N'Hủ tiếu với tôm, thịt và nước dùng thanh.', 59000),
    (N'Món chính', N'Bún riêu cua', N'Bún riêu cua với cà chua và đậu hũ.', 55000),
    (N'Món chính', N'Bún chả Hà Nội', N'Bún ăn cùng chả nướng và nước mắm pha.', 59000),
    (N'Món chính', N'Nui xào bò', N'Nui xào mềm cùng thịt bò và rau củ.', 49000),
    (N'Món chính', N'Mì Quảng gà', N'Mì Quảng với thịt gà, rau sống và đậu phộng.', 59000),
    (N'Món chính', N'Cơm bò lúc lắc', N'Cơm nóng ăn cùng bò áp chảo và rau củ.', 65000),
    (N'Đồ ăn nhẹ', N'Bánh mì thịt nướng', N'Bánh mì giòn kẹp thịt nướng và rau dưa.', 35000),
    (N'Đồ ăn nhẹ', N'Gỏi cuốn tôm thịt', N'Gỏi cuốn tôm thịt dùng kèm nước chấm.', 39000),
    (N'Đồ ăn nhẹ', N'Chả giò chiên', N'Chả giò vàng giòn, dùng kèm rau sống.', 35000),
    (N'Đồ ăn nhẹ', N'Cá viên chiên', N'Cá viên chiên nóng dùng cùng tương ớt.', 29000),
    (N'Đồ ăn nhẹ', N'Bắp xào bơ', N'Bắp ngọt xào bơ thơm.', 25000),
    (N'Đồ ăn nhẹ', N'Khoai tây lắc phô mai', N'Khoai tây chiên lắc bột phô mai.', 32000),
    (N'Bánh ngọt', N'Bánh flan caramel', N'Bánh flan mềm mịn với caramel.', 20000),
    (N'Bánh ngọt', N'Cheesecake dâu', N'Bánh phô mai mềm với sốt dâu.', 49000),
    (N'Bánh ngọt', N'Brownie chocolate', N'Bánh brownie chocolate mềm ẩm.', 35000),
    (N'Bánh ngọt', N'Bánh chuối nướng', N'Bánh chuối nướng thơm vị nước cốt dừa.', 29000)
) AS p(CategoryName, Name, Description, Price)
INNER JOIN dbo.Categories c ON c.Name = p.CategoryName
WHERE NOT EXISTS (SELECT 1 FROM dbo.Products old WHERE old.Name = p.Name);
GO

-- Idempotent cleanup for existing databases: remove StockMovements and Products.Stock
IF OBJECT_ID(N'dbo.StockMovements', N'U') IS NOT NULL
    DROP TABLE dbo.StockMovements;
GO

IF OBJECT_ID(N'dbo.CK_Products_Stock', N'C') IS NOT NULL
    ALTER TABLE dbo.Products DROP CONSTRAINT CK_Products_Stock;
GO

IF OBJECT_ID(N'dbo.DF_Products_Stock', N'D') IS NOT NULL
    ALTER TABLE dbo.Products DROP CONSTRAINT DF_Products_Stock;
GO

IF COL_LENGTH(N'dbo.Products', N'Stock') IS NOT NULL
    ALTER TABLE dbo.Products DROP COLUMN Stock;
GO
