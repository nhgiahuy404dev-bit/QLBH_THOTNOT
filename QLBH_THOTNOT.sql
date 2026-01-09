USE master;
GO
IF DB_ID('ThotNotBayNui') IS NOT NULL
BEGIN
    ALTER DATABASE ThotNotBayNui SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE ThotNotBayNui;
END
GO
CREATE DATABASE ThotNotBayNui;
GO
USE master;
GO
IF DB_ID('QLBH_THOTNOT') IS NOT NULL
BEGIN
    ALTER DATABASE QLBH_THOTNOT SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QLBH_THOTNOT;
END
GO
CREATE DATABASE QLBH_THOTNOT;
GO
USE QLBH_THOTNOT;
GO
SET QUOTED_IDENTIFIER ON;
GO

--------------------------------------------------
-- 1. BẢNG TÀI KHOẢN
--------------------------------------------------
CREATE TABLE TaiKhoan (
    Id NVARCHAR(450) NOT NULL PRIMARY KEY,
    TenDangNhap NVARCHAR(256) NOT NULL,
    Email NVARCHAR(256) NOT NULL,
    MatKhauHash NVARCHAR(MAX) NOT NULL,
    HoTen NVARCHAR(256) NULL,
    DiaChi NVARCHAR(MAX) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    VaiTro NVARCHAR(50) NOT NULL CHECK (VaiTro IN ('Admin','Customer')),
    UrlHinhAnh NVARCHAR(MAX) NULL,
    IsActive BIT DEFAULT 1 -- Added to fix 'Invalid column name' error
);
GO

--------------------------------------------------
-- 2. GIỎ HÀNG (kiêm bảng Đơn hàng)
--------------------------------------------------
CREATE TABLE GioHang (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TaiKhoanId NVARCHAR(450) NOT NULL,
    NgayCapNhat DATETIME2 DEFAULT GETDATE() NOT NULL,
    NgayDat DATETIME2 NULL,                                            -- NULL = giỏ hàng, NOT NULL = đã thành đơn
    MaDonHang AS 'DH' + RIGHT('000000' + CAST(Id AS VARCHAR(10)), 6) PERSISTED,
    TrangThai NVARCHAR(50) DEFAULT N'Chờ xác nhận' NOT NULL,
    TongTien DECIMAL(18,2) DEFAULT 0 NOT NULL,
    HoTenNguoiNhan NVARCHAR(256) NULL,
    SoDienThoai NVARCHAR(20) NULL,
    DiaChiGiaoHang NVARCHAR(MAX) NULL,
    PhuongThucGiaoHang NVARCHAR(100) NULL,
    GhiChu NVARCHAR(MAX) NULL,
    CONSTRAINT FK_GioHang_TaiKhoan FOREIGN KEY (TaiKhoanId) REFERENCES TaiKhoan(Id) ON DELETE CASCADE
);
GO

--------------------------------------------------
-- 3. GIỎ HÀNG ITEM (có đủ GiaGoc + UrlHinhAnh)
--------------------------------------------------
CREATE TABLE GioHangItem (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    GioHangId INT NOT NULL,
    SanPhamId INT NOT NULL,
    SoLuong INT NOT NULL CHECK (SoLuong >= 1),
    GiaTaiThoiDiem DECIMAL(18,2) NOT NULL,
    GiaGoc DECIMAL(18,2) NULL,
    UrlHinhAnh NVARCHAR(MAX) NULL,
    TenSanPham NVARCHAR(MAX) NULL,
    CONSTRAINT FK_GioHangItem_GioHang FOREIGN KEY (GioHangId) REFERENCES GioHang(Id) ON DELETE CASCADE
);
GO

--------------------------------------------------
-- 4. CÁC BẢNG KHÁC
--------------------------------------------------
CREATE TABLE ThuongHieu (Id INT IDENTITY PRIMARY KEY, Ten NVARCHAR(MAX) NOT NULL, UrlLogo NVARCHAR(MAX), MoTa NVARCHAR(MAX));
CREATE TABLE DanhMuc (Id INT IDENTITY PRIMARY KEY, Ten NVARCHAR(MAX) NOT NULL);

CREATE TABLE SanPham (
    Id INT IDENTITY PRIMARY KEY,
    Ten NVARCHAR(MAX) NOT NULL,
    Gia DECIMAL(18,2) NOT NULL,
    GiaGiam DECIMAL(18,2) NULL,
    MoTa NVARCHAR(MAX),
    UrlHinhAnh NVARCHAR(MAX),
    ThuongHieuId INT NOT NULL,
    DanhMucId INT NOT NULL,
    SoLuongTon INT NOT NULL,
    LuotXem INT DEFAULT 0,
    LaSanPhamMoi BIT DEFAULT 0,
    LaBanChay BIT DEFAULT 0,
    FOREIGN KEY (ThuongHieuId) REFERENCES ThuongHieu(Id) ON DELETE CASCADE,
    FOREIGN KEY (DanhMucId) REFERENCES DanhMuc(Id) ON DELETE CASCADE
);

CREATE TABLE BaiBao (
    Id INT IDENTITY PRIMARY KEY,
    TieuDe NVARCHAR(MAX) NOT NULL,
    NoiDung NVARCHAR(MAX),
    UrlHinhAnh NVARCHAR(MAX),
    NgayDang DATETIME2 NOT NULL,
    TaiKhoanId NVARCHAR(450) NULL FOREIGN KEY REFERENCES TaiKhoan(Id) ON DELETE SET NULL,
    IsActive BIT DEFAULT 1 -- Added to fix 'Invalid column name' error
);
GO
CREATE TABLE Video (
    Id INT IDENTITY PRIMARY KEY,
    TieuDe NVARCHAR(MAX) NOT NULL,
    UrlYouTube NVARCHAR(MAX) NOT NULL,
    MoTa NVARCHAR(MAX),
    TaiKhoanId NVARCHAR(450) NULL FOREIGN KEY REFERENCES TaiKhoan(Id) ON DELETE SET NULL
);
GO

--------------------------------------------------
-- 5. DỮ LIỆU MẪU ĐẶC SẢN AN GIANG (THỐT NỐT)
--------------------------------------------------
INSERT INTO TaiKhoan (Id, TenDangNhap, Email, MatKhauHash, HoTen, DiaChi, SoDienThoai, VaiTro, UrlHinhAnh, IsActive) VALUES
('1', N'Huy', N'admin@thotnotbaynui.com', N'123123', N'Huy', N'Tri Tôn, An Giang', N'0123456789', N'Admin', NULL, 1),
('2', N'KhachHang1', N'guest@thotnotbaynui.com', N'123123', N'Nguyễn Văn Khách', N'TP. Long Xuyên, An Giang', N'0987654321', N'Customer', NULL, 1);
GO

-- Thương hiệu -> Các thương hiệu thực tế từ thnot.vn
INSERT INTO ThuongHieu (Ten, UrlLogo, MoTa) VALUES
(N'An Giang Food', N'logo_angiangfood_small.jpg', N'Thương hiệu đặc sản An Giang chất lượng cao, mang hương vị Bảy Núi đến mọi nhà.');

GO

-- Danh mục -> Loại sản phẩm
INSERT INTO DanhMuc (Ten) VALUES 
(N'Đường Thốt Nốt'), 
(N'Mật Nhụy Hoa'), 
(N'Bánh & Đồ Ngọt'), 
--(N'Mắm & Khô'), 
(N'Siro & Nước Màu');
GO

-- Sản phẩm -> Dữ liệu thực tế từ thnot.vn
INSERT INTO SanPham (Ten,Gia,GiaGiam,MoTa,UrlHinhAnh,ThuongHieuId,DanhMucId,SoLuongTon,LaSanPhamMoi,LaBanChay) VALUES
-- Đường Thốt Nốt (Moun7ains & Thnot)
-- Đường Thốt Nốt
(N'Đường thốt nốt An Giang (Dạng cô đặc) 1kg', 85000, 79000, N'Đường thốt nốt dạng cô đặc hảo hạng, giữ trọn hương vị tự nhiên.', N'm7-codac.jpg', 1, 1, 100, 1, 1),
(N'Đường thốt nốt An Giang 1kg gói lá (Dạng viên)', 65000, 59000, N'Đường viên truyền thống gói trong lá thốt nốt, đậm chất dân dã.', N'm7-goila.jpg', 1, 1, 150, 0, 1),
(N'Đường thốt nốt bột 300g cao cấp', 45000, NULL, N'Đường bột tiện lợi, dễ hòa tan, dùng pha chế hoặc nấu ăn.', N'thnot-bot-300g.jpg', 1, 1, 200, 1, 1),
(N'Đường thốt nốt Hữu cơ (Organic)', 75000, NULL, N'Sản phẩm hữu cơ (Organic), an toàn tuyệt đối cho sức khỏe.', N'thnot-organic.jpg', 1, 1, 80, 1, 0),

-- Mật & Siro
(N'Mật nhụy hoa thốt nốt 330ml', 120000, 105000, N'Mật nhụy hoa thơm lừng, ngọt dịu, tốt cho sức khỏe.', N'mat-nhuy-hoa-330.jpg', 1, 2, 50, 1, 1),
(N'Mật nhụy hoa thốt nốt 200ml', 80000, NULL, N'Chai nhỏ tiện lợi dùng thử.', N'mat-nhuy-hoa-200.jpg', 1, 2, 60, 0, 0),
(N'Siro Thốt nốt Hữu cơ (Dạng lỏng)', 95000, 85000, N'Siro hữu cơ đậm đặc, thích hợp làm bánh và pha chế đồ uống.', N'siro-huuco.jpg', 1, 4, 40, 1, 0),
(N'Nước màu Thốt nốt (Chai 90ml)', 25000, NULL, N'Nước màu tự nhiên giúp món kho có màu đẹp mắt và vị đậm đà.', N'nuoc-mau-90ml.jpg', 1, 4, 300, 0, 1),

-- Bánh & Đồ Ngọt
(N'Mứt thốt nốt (Dạng sệt)', 55000, NULL, N'Mứt thốt nốt sệt dẻo, ăn kèm bánh mì hoặc làm nhân bánh cực ngon.', N'mut-thot-not.jpg', 1, 3, 40, 0, 1),
(N'Thốt nốt rim 1kg', 140000, 130000, N'Cơm thốt nốt rim đường, giòn sần sật, ngọt thanh.', N'thot-not-rim-1kg.jpg', 1, 3, 20, 1, 1),
(N'Bánh Bò Thốt Nốt Nướng (Ổ lớn)', 80000, NULL, N'Bánh bò nướng rễ tre, thơm mùi đường thốt nốt và nước cốt dừa.', N'banh-bo-nuong.jpg', 1, 3, 10, 0, 1);


GO

-- Bài báo
-- Bài báo (Dữ liệu bài viết dài, chi tiết, văn phong báo chí/chính luận)
INSERT INTO BaiBao (TieuDe, NoiDung, UrlHinhAnh, NgayDang, TaiKhoanId, IsActive) VALUES
(N'Câu chuyện thương hiệu: Thốt Nốt Bảy Núi - Hành trình giữ lửa "Vàng Ngọt" vùng biên viễn', 
N'<p style="text-align: justify;"><strong>1. Ký ức về những hàng cây chọc trời</strong></p>
<p style="text-align: justify;">Ai đã từng một lần đặt chân đến vùng Bảy Núi (Thất Sơn) - An Giang hẳn sẽ không thể nào quên được hình ảnh những hàng thốt nốt vút cao, soi bóng xuống những cánh đồng lúa xanh mướt. Với người dân Khmer nơi đây, thốt nốt không chỉ là một loài cây, mà là "cây sinh mệnh", là linh hồn của phum sóc.</p>
<p style="text-align: justify;">Thương hiệu <strong>Thốt Nốt Bảy Núi</strong> ra đời không chỉ với mục đích kinh doanh, mà trỗi dậy từ khao khát bảo tồn nghề nấu đường truyền thống đang dần mai một. Chúng tôi lớn lên dưới tán thốt nốt, uống từng giọt nước ngọt lành và chứng kiến những giọt mồ hôi mặn chát của cha ông để làm ra những tán đường vàng óng.</p>

<p style="text-align: center;"><img src="/images/banner/banner2.png" alt="Người dân leo cây thốt nốt" class="img-fluid rounded shadow" style="width: 100%;" /></p>
<p style="text-align: center;"><em>Hình ảnh người dân leo cây thốt nốt lúc bình minh - nét đẹp lao động vùng biên giới.</em></p>

<p style="text-align: justify;"><strong>2. Từ phương pháp thủ công đến quy trình chuẩn hóa</strong></p>
<p style="text-align: justify;">Nếu như trước đây, bà con thường dùng gỗ sến để bảo quản nước thốt nốt, đôi khi làm ảnh hưởng đến màu sắc và mùi vị tự nhiên, thì nay chúng tôi đã tiên phong áp dụng công nghệ thu hoạch khép kín. Nước thốt nốt sau khi lấy từ trên cây xuống sẽ được vận chuyển ngay về nhà máy trong vòng 4 tiếng, đảm bảo độ tươi ngon tinh khiết nhất.</p>
<p style="text-align: justify;">Chúng tôi gọi đó là hành trình "giữ lửa". Giữ lửa lò nấu đường luôn đỏ, và giữ lửa đam mê, tâm huyết của những nghệ nhân đã gắn bó cả đời với nghề. Mỗi sản phẩm đến tay người tiêu dùng là sự kết tinh của tinh hoa đất trời An Giang và lòng người chân chất.</p>

<p style="text-align: justify;"><strong>3. Sứ mệnh vươn xa</strong></p>
<p style="text-align: justify;">Không dừng lại ở thị trường trong nước, Thốt Nốt Bảy Núi đang từng bước chinh phục các thị trường quốc tế như Nhật Bản, Hàn Quốc và Châu Âu. Chúng tôi muốn kể cho thế giới nghe câu chuyện về vùng đất Bảy Núi huyền bí, về hương vị ngọt ngào, thanh tao mà không nơi nào có được.</p>', 
N'article-cau-chuyen.jpg', GETDATE(), '1', 1),

(N'Báo cáo chuyên đề: Giá trị Dinh dưỡng và Ứng dụng Y học của Đường Thốt Nốt Tự Nhiên', 
N'<p style="text-align: justify;"><strong>1. Giới thiệu chung</strong></p>
<p style="text-align: justify;">Đường thốt nốt (Palm Sugar) là chất làm ngọt tự nhiên được chiết xuất từ cụm hoa của cây thốt nốt. Khác với đường tinh luyện (đường cát trắng) đã bị loại bỏ hầu hết các chất dinh dưỡng trong quá trình kết tinh và tẩy trắng, đường thốt nốt giữ lại được phần lớn các khoáng chất và vitamin thiết yếu.</p>

<p style="text-align: justify;"><strong>2. Phân tích thành phần dinh dưỡng</strong></p>
<p style="text-align: justify;">Theo các nghiên cứu từ Viện Dinh dưỡng Quốc gia, trong 100g đường thốt nốt chứa:</p>
<ul style="list-style-type: square;">
    <li><strong>Khoáng chất:</strong> Sắt (Iron), Kẽm (Zinc), Canxi (Calcium), Kali (Potassium) và Phốt pho. Hàm lượng sắt trong đường thốt nốt cao gấp 60 lần so với đường cát trắng, hỗ trợ tích cực cho người thiếu máu.</li>
    <li><strong>Chất chống oxy hóa:</strong> Polyphenol giúp ngăn ngừa các gốc tự do, làm chậm quá trình lão hóa.</li>
    <li><strong>Chỉ số đường huyết (GI):</strong> Thốt nốt có chỉ số GI khoảng 35 (so với 65-100 của đường kính), là lựa chọn an toàn hơn cho người cần kiểm soát lượng đường trong máu (khi dùng lượng vừa phải).</li>
</ul>

<p style="text-align: center;"><img src="/images/banner/banner1.png" alt="So sánh đường thốt nốt và đường cát" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>3. Công dụng đối với sức khỏe</strong></p>
<p style="text-align: justify;"><em>Thanh lọc cơ thể:</em> Trong y học cổ truyền Ấn Độ (Ayurveda), đường thốt nốt được dùng để làm sạch đường hô hấp, phổi và dạ dày. Nó giúp đào thải độc tố ra khỏi cơ thể qua đường bài tiết.</p>
<p style="text-align: justify;"><em>Hỗ trợ tiêu hóa:</em> Ăn một miếng nhỏ đường thốt nốt sau bữa ăn giúp kích thích các enzyme tiêu hóa, giảm tình trạng đầy bụng, khó tiêu.</p>
<p style="text-align: justify;"><em>Giảm đau bụng kinh:</em> Nhờ hàm lượng vi khoáng phong phú, trà gừng pha đường thốt nốt là bài thuốc dân gian hiệu quả để giảm các cơn đau co thắt ở phụ nữ.</p>', 
N'article-cong-dung.jpg', GETDATE(), '1', 1),

(N'Quy trình sản xuất Đường Thốt Nốt Bảy Núi: Từ ngọn cây đến bàn ăn', 
N'<p style="text-align: justify;">Để làm ra những tán đường thốt nốt thơm ngon, chuẩn vị, người dân Bảy Núi phải trải qua một quy trình lao động cực nhọc và tỉ mỉ, đòi hỏi sự kiên nhẫn và kinh nghiệm dày dạn.</p>
<p style="text-align: justify;"><strong>Bước 1: Leo cây và thu hoạch nước (Thốt nốt chua)</strong></p>
<p style="text-align: justify;">Công việc bắt đầu từ tờ mờ sáng. Người thợ leo (gọi là "ăn cơm dưới đất, làm việc trên trời") phải trèo lên những cây thốt nốt cao từ 20-30m. Họ dùng dao bén cắt một lớp mỏng ở đầu cụm hoa, sau đó dùng can nhựa hoặc ống tre để hứng nước chảy ra. Nước này rất ngọt và thơm, nhưng dễ bị lên men chua dưới ánh nắng mặt trời.</p>

<p style="text-align: justify;"><strong>Bước 2: Sơ chế và Lọc tạp chất</strong></p>
<p style="text-align: justify;">Nước sau khi thu hoạch (khoảng 10-15 lít/cây/đêm) được mang về lò nấu ngay lập tức. Trước khi nấu, nước được lọc qua vải màn sạch để loại bỏ côn trùng, bụi phấn hoa và tạp chất.</p>

<p style="text-align: justify;"><strong>Bước 3: Nấu đường (Cô đặc)</strong></p>
<p style="text-align: justify;">Đây là công đoạn quan trọng nhất quyết định chất lượng đường. Nước được đổ vào chảo gang lớn (gọi là chảo "bảy gan"), đun trên lò trấu cháy rực. Người thợ phải túc trực bên lò lửa suốt 4-5 tiếng đồng hồ, tay đảo liên tục để đường không bị khét. Mùi thơm của đường bắt đầu lan tỏa khắp xóm làng.</p>

<p style="text-align: center;"><img src="/images/banner/banner2.png" alt="Nấu đường thủ công" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>Bước 4: Đánh đường và Đổ khuôn</strong></p>
<p style="text-align: justify;">Khi nước đường cô đặc lại, chuyển sang màu vàng nâu cánh gián và đạt độ sánh quy định, chảo được nhấc ra khỏi lò. Người thợ dùng đũa cả lớn đánh mạnh, đều tay để tạo độ mịn và giúp đường kết tinh. Sau đó, đường nóng hổi được đổ vào các khuôn tròn (làm bằng lá thốt nốt hoặc ống tre) hoặc đổ vào hũ.</p>
<p style="text-align: justify;">Sản phẩm hoàn thiện có vị ngọt thanh, béo nhẹ, tan ngay trong miệng và để lại dư vị thơm lừng đặc trưng.</p>', 
N'article-quy-trinh.jpg', GETDATE(), '1', 1),

(N'Báo cáo Chiến lược: Tầm nhìn Phát triển Ngành hàng Thốt Nốt An Giang 2025-2030', 
N'<p style="text-align: justify;"><strong>1. Bối cảnh và Tiềm năng</strong></p>
<p style="text-align: justify;">Tỉnh An Giang hiện sở hữu vùng nguyên liệu thốt nốt lớn nhất cả nước và khu vực Đông Nam Á với tổng số lượng cây đang khai thác thương mại ước tính trên <strong>35.000 cây</strong>. Với xu hướng tiêu dùng xanh và thực phẩm Organic đang lên ngôi trên toàn cầu, thốt nốt An Giang đứng trước cơ hội trở thành mặt hàng xuất khẩu chủ lực của tỉnh.</p>

<p style="text-align: justify;"><strong>2. Thực trạng sản xuất</strong></p>
<table class="table table-bordered table-hover">
    <thead class="table-dark">
        <tr>
            <th>Tiêu chí</th>
            <th>Giai đoạn 2020-2024</th>
            <th>Mục tiêu 2025</th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td>Sản lượng đường thô</td>
            <td>5.500 - 6.000 tấn</td>
            <td>7.500 tấn</td>
        </tr>
        <tr>
            <td>Tỷ lệ chế biến sâu</td>
            <td>15%</td>
            <td>40%</td>
        </tr>
        <tr>
            <td>Sản phẩm OCOP</td>
            <td>5 sản phẩm (3 sao)</td>
            <td>10 sản phẩm (4-5 sao)</td>
        </tr>
    </tbody>
</table>

<p style="text-align: justify;"><strong>3. Thách thức đang đối mặt</strong></p>
<p style="text-align: justify;">Mặc dù tiềm năng lớn, nhưng ngành hàng vẫn đối mặt với thiếu hụt lao động trẻ (do nghề leo cây nguy hiểm và vất vả), công nghệ chế biến tại các hộ gia đình còn thô sơ, và tình trạng đường giả, đường pha trộn làm ảnh hưởng uy tín thương hiệu.</p>

<p style="text-align: justify;"><strong>4. Giải pháp và Kiến nghị</strong></p>
<p style="text-align: justify;">UBND tỉnh đã phê duyệt đề án "Bảo tồn và phát triển thương hiệu Thốt Nốt Bảy Núi", trong đó tập trung hỗ trợ máy móc thiết bị cho các hợp tác xã, chuyển giao quy trình sản xuất đường sạch, và xúc tiến thương mại trên các sàn thương mại điện tử.</p>', 
N'article-bao-cao.jpg', GETDATE(), '1', 1),

(N'Du lịch trải nghiệm: Một ngày làm "nông dân thốt nốt" tại Tri Tôn', 
N'<p style="text-align: justify;"><strong>1. Đánh thức bình minh trên ngọn cây</strong></p>
<p style="text-align: justify;">Khi sương sớm còn phủ trắng xóa những cánh đồng Tịnh Biên, du khách sẽ bắt đầu hành trình trải nghiệm cùng người dân bản địa. Bạn sẽ được tận mắt chứng kiến kỹ thuật leo cây điêu luyện của những "người nhện" vùng Bảy Núi. Không dây bảo hộ, chỉ với một chiếc thang tre thô sơ ốp vào thân cây, họ thoăn thoắt leo lên độ cao 20m để thu hoạch từng ống tre nước ngọt lành.</p>

<p style="text-align: center;"><img src="/images/banner/banner2.png" alt="Leo cây thốt nốt" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>2. Tự tay nấu mẻ đường đầu tiên</strong></p>
<p style="text-align: justify;">Tại lò đường truyền thống, du khách sẽ được hướng dẫn cách lọc nước, nhóm lửa và kiên nhẫn khuấy chảo đường. Cảm giác được nếm thử miếng đường nóng hổi do chính tay mình sên là một trải nghiệm "ngọt ngào" đúng nghĩa mà không tour du lịch sang trọng nào có được.</p>

<p style="text-align: justify;"><strong>3. Thưởng thức đặc sản dưới tán cây</strong></p>
<p style="text-align: justify;">Kết thúc buổi lao động, mâm cơm dân dã được dọn ra ngay dưới gốc thốt nốt già: ly nước thốt nốt tươi mát lạnh, bánh bò nướng thơm lừng và gà đốt lá chúc. Đây là xu hướng du lịch nông nghiệp (Farmstay) đang được tỉnh An Giang khuyến khích phát triển.</p>', 
N'article-du-lich.jpg', GETDATE(), '1', 1),

(N'Sự trỗi dậy của Vang Thốt Nốt: Khi "quốc hồn quốc túy" vươn tầm đẳng cấp', 
N'<p style="text-align: justify;"><strong>1. Từ nước giải khát dân dã đến thức uống thượng hạng</strong></p>
<p style="text-align: justify;">Nước thốt nốt tươi nếu để quá 6 tiếng sẽ tự lên men chua (còn gọi là nước thốt nốt chua hay "thốt nốt chu"). Nắm bắt quy luật tự nhiên này, các nghệ nhân đã nghiên cứu quy trình ủ lên men có kiểm soát để tạo ra loại Vang Thốt Nốt (Palm Wine) độc đáo với nồng độ cồn nhẹ, vị chua thanh và hậu ngọt dịu.</p>

<p style="text-align: justify;"><strong>2. Quy trình ủ men kỳ công</strong></p>
<p style="text-align: justify;">Không dùng men công nghiệp, vang thốt nốt được lên men nhờ các loại gỗ vỏ cây bí truyền của người Khmer (như gỗ sến, gỗ rễ). Quá trình ủ kéo dài từ 3-6 tháng trong các chum sành chôn dưới đất để giữ nhiệt độ ổn định. Rượu thành phẩm có màu trắng đục như sữa hoặc vàng nhạt, sủi tăm nhẹ như Champagne.</p>

<p style="text-align: center;"><img src="/images/banner/banner1.png" alt="Vang thốt nốt" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>3. Tiềm năng xuất khẩu</strong></p>
<p style="text-align: justify;">Hiện nay, sản phẩm "Vang Thốt Nốt Bảy Núi" đã được đóng chai thủy tinh sang trọng, có tem truy xuất nguồn gốc và đang được chào hàng tại các hội chợ thực phẩm quốc tế tại Thái Lan và Campuchia.</p>', 
N'article-vang.jpg', GETDATE(), '1', 1),

(N'Top 5 món ngon "khó cưỡng" từ đường thốt nốt An Giang bạn phải thử', 
N'<p style="text-align: justify;">Đường thốt nốt không chỉ để nấu chè, mà còn là linh hồn của rất nhiều món ăn đặc sản miền Tây. Dưới đây là 5 món ngon nức tiếng:</p>
<p style="text-align: justify;"><strong>1. Bánh bò thốt nốt (Bánh bò nướng/hấp)</strong></p>
<p style="text-align: justify;">Màu vàng ươm bắt mắt, cốt bánh mềm xốp rễ tre, vị ngọt thanh hòa quyện cùng vị béo của nước cốt dừa. Đây là món quà vặt "quốc dân" của xứ Bảy Núi.</p>

<p style="text-align: justify;"><strong>2. Chè thốt nốt sữa tươi</strong></p>
<p style="text-align: justify;">Cơm thốt nốt dẻo giòn sần sật, rim nhẹ với đường thốt nốt rồi chan ngập sữa tươi ướp lạnh. Món giải nhiệt "đỉnh cao" cho những ngày hè oi bức.</p>
<p style="text-align: center;"><img src="/images/banner/banner2.png" alt="Chè thốt nốt" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>3. Cá kho tộ nước màu thốt nốt</strong></p>
<p style="text-align: justify;">Nước màu thắng từ đường thốt nốt cho màu nâu đỏ hổ phách tuyệt đẹp và mùi thơm dịu, giúp món cá lóc kho tộ trở nên đậm đà, không bị đắng như nước màu đường cát.</p>
<p style="text-align: justify;"><strong>4. Gỏi sầu đâu trộn đường thốt nốt</strong></p>
<p style="text-align: justify;">Vị đắng của lá sầu đâu được cân bằng hoàn hảo bởi vị ngọt đậm đà của nước mắm me pha đường thốt nốt.</p>
<p style="text-align: justify;"><strong>5. Bánh kẹp cuốn thốt nốt</strong></p>
<p style="text-align: justify;">Lớp vỏ bánh giòn tan thơm mùi trứng gà và đường thốt nốt, ăn vui miệng nhưng rất dễ "gây nghiện".</p>', 
N'article-mon-ngon.jpg', GETDATE(), '1', 1),

(N'Hợp tác xã Thốt Nốt: Điểm tựa vững chắc cho người nông dân Khmer', 
N'<p style="text-align: justify;"><strong>1. Liên kết để vươn xa</strong></p>
<p style="text-align: justify;">Trước đây, bà con Khmer thường sản xuất nhỏ lẻ, bị thương lái ép giá. Sự ra đời của các Hợp tác xã (HTX) Thốt Nốt tại Tịnh Biên đã thay đổi hoàn toàn cục diện. HTX đứng ra bao tiêu đầu ra, cung cấp trang thiết bị nấu đường đạt chuẩn vệ sinh an toàn thực phẩm.</p>
<p style="text-align: justify;"><strong>2. Nâng cao đời sống</strong></p>
<p style="text-align: justify;">Nhờ bán được giá cao và ổn định, thu nhập của các hộ xã viên đã tăng 30-40%. Nhiều hộ đã thoát nghèo bền vững, con em được đến trường đầy đủ. Cây thốt nốt thực sự đã trở thành "cây xóa đói giảm nghèo".</p>

<p style="text-align: center;"><img src="/images/banner/banner1.png" alt="Hợp tác xã" class="img-fluid rounded shadow" style="width: 100%;" /></p>

<p style="text-align: justify;"><strong>3. Giữ gìn bản sắc</strong></p>
<p style="text-align: justify;">HTX còn tổ chức các lớp truyền nghề cho thanh niên, khuyến khích thế hệ trẻ bám đất, bám làng, gìn giữ nghề truyền thống của cha ông thay vì bỏ đi làm ăn xa.</p>', 
N'article-htx.jpg', GETDATE(), '1', 1);
GO

-- Video
INSERT INTO Video (TieuDe, UrlYouTube, MoTa, TaiKhoanId) VALUES
(N'Quy trình sản xuất đường thốt nốt Moun7ains', N'https://www.youtube.com/embed/example1', N'Khám phá quy trình khép kín đảm bảo vệ sinh an toàn thực phẩm.', '1'),
(N'Cách nấu chè thốt nốt ngon chuẩn vị', N'https://www.youtube.com/embed/example2', N'Hướng dẫn nấu chè thốt nốt giả nhiệt mùa hè.', '1');
GO

-- Reviews (DanhGia / DanhGium logic)
CREATE TABLE YeuThich (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TaiKhoanId NVARCHAR(450) NOT NULL,
    SanPhamId INT NOT NULL,
    NgayYeuThich DATETIME2 DEFAULT GETDATE() NOT NULL,
    CONSTRAINT UK_YeuThich UNIQUE (TaiKhoanId, SanPhamId),
    CONSTRAINT FK_YeuThich_TaiKhoan FOREIGN KEY (TaiKhoanId) REFERENCES TaiKhoan(Id) ON DELETE CASCADE,
    CONSTRAINT FK_YeuThich_SanPham FOREIGN KEY (SanPhamId) REFERENCES SanPham(Id) ON DELETE CASCADE
);

CREATE TABLE DanhGia (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SanPhamId INT NOT NULL,
    TaiKhoanId NVARCHAR(450) NOT NULL,
    Diem INT NOT NULL CHECK (Diem >= 0),
    BinhLuan NVARCHAR(MAX) NULL,
    NgayDanhGia DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_DanhGia_SanPham FOREIGN KEY (SanPhamId) 
        REFERENCES SanPham(Id) ON DELETE CASCADE,

    CONSTRAINT FK_DanhGia_TaiKhoan FOREIGN KEY (TaiKhoanId) 
        REFERENCES TaiKhoan(Id) ON DELETE CASCADE
);
GO

INSERT INTO DanhGia (SanPhamId, TaiKhoanId, Diem, BinhLuan) VALUES
(1, '2', 5, N'Đường cô đặc dùng rất dôi, thơm lừng!'),
(5, '2', 5, N'Mật nhụy hoa uống với đá rất mát, ngọt thanh.'),
(10, '2', 4, N'Thốt nốt rim ăn giòn, ngon nhưng hơi ngọt so với mình (mình ít ăn ngọt).');
GO

-- Liên hệ
CREATE TABLE LienHe (
    Id INT IDENTITY(1,1) PRIMARY KEY,                 
    TaiKhoanId NVARCHAR(450) NULL,                   
    Email NVARCHAR(450) NOT NULL,                     
    NoiDung NVARCHAR(MAX) NOT NULL,                   
    NgayGui DATETIME2 NOT NULL DEFAULT GETDATE(),     
    PhanHoi NVARCHAR(MAX) NULL,                       
    NgayPhanHoi DATETIME2 NULL,                       

    CONSTRAINT FK_LienHe_TaiKhoan FOREIGN KEY (TaiKhoanId)
        REFERENCES TaiKhoan(Id) 
        ON DELETE SET NULL
);
GO
INSERT INTO LienHe (TaiKhoanId, Email, NoiDung) VALUES
('2', N'guest@thotnotbaynui.com', N'Cho mình hỏi mua sỉ đường Moun7ains thì giá thế nào?');
GO

-- Phiếu nhập
SET QUOTED_IDENTIFIER ON;
GO
CREATE TABLE PhieuNhap (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MaPhieuNhap AS 'PN' + RIGHT('000000' + CAST(Id AS VARCHAR(10)), 6) PERSISTED,
    NgayNhap DATETIME2 DEFAULT GETDATE(),
    NguoiNhap NVARCHAR(256), 
    GhiChu NVARCHAR(MAX),
    TongTien DECIMAL(18,2) DEFAULT 0
);

CREATE TABLE ChiTietPhieuNhap (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    PhieuNhapId INT NOT NULL,
    SanPhamId INT NOT NULL,
    SoLuongNhap INT NOT NULL CHECK (SoLuongNhap > 0),
    GiaNhap DECIMAL(18,2) NOT NULL CHECK (GiaNhap >= 0),
    ThanhTien AS (SoLuongNhap * GiaNhap) PERSISTED,
    
    CONSTRAINT FK_CTPN_PhieuNhap FOREIGN KEY (PhieuNhapId) REFERENCES PhieuNhap(Id) ON DELETE CASCADE,
    CONSTRAINT FK_CTPN_SanPham FOREIGN KEY (SanPhamId) REFERENCES SanPham(Id) ON DELETE CASCADE
);
GO

PRINT '=== DATABASE INITIALIZED FOR THOT NOT BAY NUI (ENRICHED) ===';