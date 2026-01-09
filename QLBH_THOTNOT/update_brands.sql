SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Insert new Brand if not exists
IF NOT EXISTS (SELECT 1 FROM ThuongHieu WHERE Ten = N'An Giang Food')
BEGIN
    INSERT INTO ThuongHieu (Ten, UrlLogo, MoTa)
    VALUES (N'An Giang Food', N'logo_angiangfood_small.jpg', N'Thương hiệu đặc sản An Giang chất lượng cao, mang hương vị Bảy Núi đến mọi nhà.');
END

-- 2. Get the Id of the new Brand
DECLARE @NewBrandId INT;
SELECT @NewBrandId = Id FROM ThuongHieu WHERE Ten = N'An Giang Food';

-- 3. Update ALL products to this Brand
UPDATE SanPham SET ThuongHieuId = @NewBrandId;

-- 4. Delete other Brands
DELETE FROM ThuongHieu WHERE Id <> @NewBrandId;
