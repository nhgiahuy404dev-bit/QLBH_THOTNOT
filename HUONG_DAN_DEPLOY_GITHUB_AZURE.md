# HƯỚNG DẪN CHI TIẾT: ĐƯA WEB ASP.NET LÊN AZURE QUA GITHUB

Tài liệu này hướng dẫn từng bước cách đưa dự án `QLBH_THOTNOT` lên hosting (Microsoft Azure) sử dụng GitHub để quản lý mã nguồn và tự động deploy (CI/CD).

## CÁC BƯỚC CHUẨN BỊ
1.  **Tài khoản GitHub**: Đã đăng ký tại [github.com](https://github.com).
2.  **Tài khoản Azure**: Đã đăng ký tại [portal.azure.com](https://portal.azure.com) (Sinh viên có thể dùng gói Azure for Students miễn phí).
3.  **Git đã cài đặt**: Máy tính đã cài Git (kiểm tra bằng lệnh `git --version`).

---

## PHẦN 1: ĐƯA MÃ NGUỒN LÊN GITHUB

Để hosting lấy được code, trước tiên code phải nằm trên GitHub.

### Bước 1.1: Tạo Repository trên GitHub
1.  Truy cập [GitHub - New Repository](https://github.com/new).
2.  **Repository name**: Đặt tên ví dụ `QLBH_THOTNOT`.
3.  **Public/Private**: Chọn **Public** (nếu dùng gói Free của Azure) hoặc Private.
4.  **Không tích chọn** các mục "Add a README file", ".gitignore".
5.  Nhấn **Create repository**.

### Bước 1.2: Cấu hình Git tại máy tính (Chỉ làm 1 lần)
Mở **Command Prompt (CMD)** hoặc **Terminal** ngay tại thư mục dự án của bạn:
`d:\HOC\ThuongMaiDienTu\DTH225653_NguyenHoangGiaHuy\QLBH_THOTNOT`

Chạy lần lượt các lệnh sau:

1.  **Khởi tạo Git:**
    ```bash
    git init
    ```

2.  **Tạo file .gitignore** (QUAN TRỌNG: để tránh lỗi khi upload file rác):
    ```bash
    dotnet new gitignore
    ```

3.  **Thêm file vào Git:**
    ```bash
    git add .
    ```

4.  **Lưu trạng thái (Commit):**
    ```bash
    git commit -m "Khoi tao du an lan dau"
    ```

5.  **Kết nối với GitHub** (Thay `USERNAME` bằng tên GitHub của bạn):
    ```bash
    git branch -M main
    git remote add origin https://github.com/USERNAME/QLBH_THOTNOT.git
    git push -u origin main
    ```
    *(Lúc này sẽ có cửa sổ yêu cầu đăng nhập GitHub, bạn hãy đăng nhập để hoàn tất).*

---

## PHẦN 2: TẠO WEB APP TRÊN AZURE

### Bước 2.1: Tạo App Service
1.  Truy cập [Azure Portal](https://portal.azure.com).
2.  Tìm kiếm từ khóa "App Services" và chọn nó.
3.  Nhấn nút **+ Create** -> **Web App**.
4.  Điền thông tin ở tab **Basics**:
    *   **Subscription**: Chọn gói đăng ký của bạn.
    *   **Resource Group**: Nhấn *Create new* -> đặt tên `QLBH_Group`.
    *   **Name**: Tên website (duy nhất toàn cầu), ví dụ: `qlbh-thotnot-huy`. (Website sẽ là `qlbh-thotnot-huy.azurewebsites.net`).
    *   **Publish**: Chọn **Code**.
    *   **Runtime stack**: Chọn phiên bản .NET phù hợp (thường là **.NET 6 (LTS)** hoặc **.NET 8 (LTS)** tùy vào project của bạn).
    *   **Operating System**: Chọn **Windows** (vì đây là ASP.NET, Windows chạy ổn định nhất cho người mới).
    *   **Pricing Plan**: Chọn gói **Free F1** (Miễn phí) hoặc **Shared D1** để tiết kiệm chi phí.

### Bước 2.2: Cấu hình GitHub Deployment
1.  Sau khi tạo xong Web App, vào trang quản lý của App đó.
2.  Ở menu bên trái, tìm mục **Deployment** -> chọn **Deployment Center**.
3.  Tại tab **Settings**:
    *   **Source**: Chọn **GitHub**.
    *   Đăng nhập GitHub nếu được hỏi.
    *   **Organization**: Chọn tên tài khoản GitHub của bạn.
    *   **Repository**: Chọn `QLBH_THOTNOT`.
    *   **Branch**: Chọn `main`.
4.  Nhấn nút **Save** ở góc trên cùng.

> **Kết quả:** Azure sẽ tự động lấy code từ GitHub về và bắt đầu cài đặt. Bạn có thể xem tab **Logs** để biết khi nào xong.

---

## PHẦN 3: CẤU HÌNH CƠ SỞ DỮ LIỆU (DATABASE)

Web App trên Azure **KHÔNG THỂ** kết nối tới SQL Server trên máy tính cá nhân của bạn. Bạn cần tạo một Database trên Azure.

### Bước 3.1: Tạo Azure SQL Database
1.  Trên Azure Portal, tìm kiếm "SQL Databases".
2.  Nhấn **+ Create**.
3.  Điền thông tin:
    *   **Resource Group**: Chọn `QLBH_Group` (giống bước trên).
    *   **Database name**: Ví dụ `QLBH_DB`.
    *   **Server**: Nhấn *Create new*:
        *   Server name: `sql-server-huy` (tên duy nhất).
        *   Location: Chọn cùng vùng với Web App (ví dụ Southeast Asia).
        *   Authentication: Chọn **Use SQL authentication**.
        *   Điền Admin login và Password (HÃY GHI NHỚ MẬT KHẨU NÀY).
    *   **Pricing tier**: Cực kỳ quan trọng! Chọn **Basic** hoặc **Free** (nếu có gói Student) để không bị trừ tiền nhiều. Chọn "Locally-redundant backup".
4.  Nhấn **Network** (tab tiếp theo):
    *   **Firewall rules**: Chọn **YES** ở mục "Allow Azure services and resources to access this server" (Để Web App kết nối được).
    *   Chọn **YES** ở "Add current client IP address" (Để máy bạn kết nối được vào để quản lý).
5.  Nhấn **Review + Create** -> **Create**.

### Bước 3.2: Đưa dữ liệu lên Database Azure
1.  Mở **SQL Server Management Studio (SSMS)** trên máy bạn.
2.  Connect to Server mới tạo:
    *   Server name: `sql-server-huy.database.windows.net` (Lấy trong Azure).
    *   Authentication: SQL Server Authentication.
    *   Login/Password: Đã tạo ở bước 3.1.
3.  Mở file `QLBH_THOTNOT.sql` của bạn trong SSMS.
4.  Đảm bảo script chạy trên database mới (`QLBH_DB`) và nhấn **Execute**.

### Bước 3.3: Kết nối Web App với Database
1.  Mở lại trang quản lý **Web App** trên Azure.
2.  Menu trái -> **Settings** -> **Configuration**.
3.  Mục **Connection strings**: Nhấn **+ New connection string**.
    *   **Name**: `DefaultConnection` (Hoặc tên chuỗi kết nối trong file `appsettings.json` của bạn).
    *   **Value**: Lấy "ADO.NET connection string" từ trang quản lý SQL Database, thay `password` bằng mật khẩu thật của bạn.
    *   **Type**: SQLAzure.
4.  Nhấn **OK** -> **Save**.

---

## PHẦN 4: KIỂM TRA

1.  Truy cập vào đường dẫn: `https://qlbh-thotnot-huy.azurewebsites.net`.
2.  Nếu trang web hiện lên -> Thành công!
3.  Nếu báo lỗi, hãy kiểm tra lại:
    *   Connection String đã đúng tên và mật khẩu chưa?
    *   Trong code `Program.cs` có đọc đúng tên Connection String không?

Chúc bạn thành công!
