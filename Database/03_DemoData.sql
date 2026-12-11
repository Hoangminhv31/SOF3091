/* =====================================================================
   03_DemoData.sql – Dữ liệu DEMO cho báo cáo, xuất file và Trợ lý AI.
   - Chạy SAU 01_CreateStore.sql (và sau khi đã có tài khoản Admin).
   - Idempotent: nếu đã có đơn mã DEMO% thì không làm gì.
   - Xóa dữ liệu demo:  DELETE FROM dbo.Orders WHERE OrderCode LIKE N'DEMO%';  (OrderItems xóa theo nếu có CASCADE)
   ===================================================================== */
USE DuanNetDb;
GO
SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM dbo.Orders WHERE OrderCode LIKE N'DEMO%')
BEGIN
    PRINT N'Đã có dữ liệu demo – bỏ qua.';
    RETURN;
END;

DECLARE @adminId INT = (SELECT TOP (1) StaffUserId FROM dbo.StaffUsers WHERE Role = N'Admin' ORDER BY StaffUserId);

-- 1) 60 đơn HOÀN TẤT rải đều 30 ngày gần nhất (giờ bán hàng 08:00–20:00 giờ VN)
;WITH n AS (SELECT TOP (60) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Orders (OrderCode, CustomerName, Phone, Note, Status, Total, CreatedAt, CompletedAt, StaffUserId,
                        FulfillmentType, TableNumber, PaymentMethod, PaymentStatus)
SELECT N'DEMO' + RIGHT(N'000' + CAST(i AS NVARCHAR(3)), 3),
       N'Khách demo ' + CAST(i AS NVARCHAR(3)),
       N'09000000' + RIGHT(N'00' + CAST(i % 100 AS NVARCHAR(2)), 2),
       N'Dữ liệu demo',
       N'Completed', 0,
       DATEADD(MINUTE, 60 + (i * 37) % 720, CAST(CAST(DATEADD(DAY, -(i % 30), SYSUTCDATETIME()) AS DATE) AS DATETIME2)),
       NULL,
       CASE WHEN i % 3 = 0 THEN NULL ELSE @adminId END,           -- 1/3 là đơn khách đặt qua QR
       CASE WHEN i % 3 = 1 THEN N'DineIn' ELSE N'Pickup' END,
       CASE WHEN i % 3 = 1 THEN (i % 10) + 1 ELSE NULL END,
       CASE WHEN i % 4 = 0 THEN N'BankTransfer' ELSE N'Cash' END,
       N'Paid'
FROM n;

UPDATE dbo.Orders SET CompletedAt = DATEADD(MINUTE, 10, CreatedAt)
WHERE OrderCode LIKE N'DEMO%' AND Status = N'Completed';

-- 2) Đơn để demo luồng xử lý: 3 đơn QR chờ xác nhận, 1 đã xác nhận, 1 đã hủy
INSERT INTO dbo.Orders (OrderCode, CustomerName, Phone, Note, Status, Total, CreatedAt, StaffUserId,
                        FulfillmentType, PaymentMethod, PaymentStatus)
VALUES (N'DEMOPEND01', N'Nguyễn Văn An',  N'0900000001', N'Demo: đơn QR chờ xác nhận (tiền mặt)',      N'Pending',   0, SYSUTCDATETIME(), NULL, N'Pickup', N'Cash',         N'Unpaid'),
       (N'DEMOPEND02', N'Trần Thị Bình',  N'0900000002', N'Demo: đơn QR chờ xác nhận (chuyển khoản)',  N'Pending',   0, SYSUTCDATETIME(), NULL, N'Pickup', N'BankTransfer', N'Unpaid'),
       (N'DEMOPEND03', N'Lê Hoàng Cường', N'0900000003', N'Demo: đơn QR dùng để thử HỦY đơn',          N'Pending',   0, SYSUTCDATETIME(), NULL, N'Pickup', N'Cash',         N'Unpaid'),
       (N'DEMOCONF01', N'Phạm Thu Dung',  N'0900000004', N'Demo: đơn đã xác nhận, chờ hoàn tất',       N'Confirmed', 0, SYSUTCDATETIME(), NULL, N'Pickup', N'Cash',         N'Unpaid');

INSERT INTO dbo.Orders (OrderCode, CustomerName, Phone, Note, Status, Total, CreatedAt, StaffUserId,
                        FulfillmentType, PaymentMethod, PaymentStatus, CancellationReason, CancelledAt)
VALUES (N'DEMOCANC01', N'Võ Minh Em', N'0900000005', N'Demo: đơn đã hủy (không tính doanh thu)', N'Cancelled', 0,
        DATEADD(DAY, -1, SYSUTCDATETIME()), NULL, N'Pickup', N'Cash', N'Unpaid', N'Khách đổi ý', DATEADD(DAY, -1, SYSUTCDATETIME()));

-- 3) Món cho từng đơn (1–3 món, số lượng 1–3) rồi tính lại Total
INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, LineTotal)
SELECT o.OrderId, p.ProductId, p.Name, p.Price, q.Qty, p.Price * q.Qty
FROM dbo.Orders o
CROSS APPLY (SELECT TOP (1 + (o.OrderId % 3)) pr.ProductId, pr.Name, pr.Price
             FROM dbo.Products pr WHERE pr.IsAvailable = 1
             ORDER BY CHECKSUM(pr.ProductId, o.OrderId)) p
CROSS APPLY (SELECT 1 + ABS(CHECKSUM(p.ProductId, o.OrderId)) % 3 AS Qty) q
WHERE o.OrderCode LIKE N'DEMO%';

UPDATE o SET o.Total = s.Total
FROM dbo.Orders o
JOIN (SELECT OrderId, SUM(LineTotal) AS Total FROM dbo.OrderItems GROUP BY OrderId) s ON s.OrderId = o.OrderId
WHERE o.OrderCode LIKE N'DEMO%';

PRINT N'Đã tạo dữ liệu demo: 60 đơn hoàn tất + 3 chờ xác nhận + 1 đã xác nhận + 1 đã hủy.';
SELECT Status, COUNT(*) AS SoDon, SUM(Total) AS TongTien FROM dbo.Orders WHERE OrderCode LIKE N'DEMO%' GROUP BY Status;
GO
