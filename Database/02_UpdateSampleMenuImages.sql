-- Cập nhật đường dẫn ảnh cho 11 món đã tạo trong wwwroot/images/menu/
UPDATE dbo.Products
SET ImageUrl = CASE Name
    WHEN N'Bánh sừng bò' THEN N'/images/menu/banh-sung-bo.jpg'
    WHEN N'Tiramisu' THEN N'/images/menu/tiramisu.jpg'
    WHEN N'Bạc xỉu' THEN N'/images/menu/bac-xiu.jpg'
    WHEN N'Trà đào cam sả' THEN N'/images/menu/tra-dao-cam-sa.jpg'
    WHEN N'Bánh flan caramel' THEN N'/images/menu/banh-flan-caramel.jpg'
    WHEN N'Cheesecake dâu' THEN N'/images/menu/cheesecake-dau.jpg'
    WHEN N'Brownie chocolate' THEN N'/images/menu/brownie-chocolate.jpg'
    WHEN N'Bánh chuối nướng' THEN N'/images/menu/banh-chuoi-nuong.jpg'
    WHEN N'Nước cam tươi' THEN N'/images/menu/nuoc-cam-tuoi.jpg'
    WHEN N'Nước ép dưa hấu' THEN N'/images/menu/nuoc-ep-dua-hau.jpg'
    WHEN N'Nước ép ổi' THEN N'/images/menu/nuoc-ep-oi.jpg'
    ELSE ImageUrl
END
WHERE Name IN (
    N'Bánh sừng bò',
    N'Tiramisu',
    N'Bạc xỉu',
    N'Trà đào cam sả',
    N'Bánh flan caramel',
    N'Cheesecake dâu',
    N'Brownie chocolate',
    N'Bánh chuối nướng',
    N'Nước cam tươi',
    N'Nước ép dưa hấu',
    N'Nước ép ổi'
);
GO
