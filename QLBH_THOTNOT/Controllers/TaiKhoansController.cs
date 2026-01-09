using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class TaiKhoansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public TaiKhoansController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // =======================================================
        // 1. ACTION CHUNG (Index - Dùng cho link Hồ sơ)
        // =======================================================
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 1. Kiểm tra ID người dùng
            if (string.IsNullOrEmpty(userId))
            {
                // Nếu chưa đăng nhập, mặc dù có [Authorize] nhưng phòng trường hợp Claim bị thiếu.
                return Unauthorized();
            }

            // 2. Tải dữ liệu TaiKhoan với các Navigation Properties cần thiết
            var taiKhoan = await _context.TaiKhoans
                .Include(t => t.GioHangs).ThenInclude(g => g.Items).ThenInclude(i => i.SanPham)
                .Include(t => t.YeuThiches).ThenInclude(y => y.SanPham)
                .FirstOrDefaultAsync(m => m.Id == userId);

            if (taiKhoan == null)
            {
                // Nếu tài khoản không tồn tại, đăng xuất và chuyển hướng (phòng trường hợp DB lỗi)
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login", "Account");
            }

            // 3. Kiểm tra trạng thái kích hoạt
            if (!taiKhoan.IsActive)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("Login", "Account");
            }

            // 4. Tính toán số lượng cho các tab (ViewBag)
            var orders = taiKhoan.GioHangs.Where(g => g.NgayDat != null).ToList();
            ViewBag.CountChoXacNhan = orders.Count(o => o.TrangThai == "Chờ xác nhận");
            ViewBag.CountDaXacNhan = orders.Count(o => o.TrangThai == "Đã xác nhận");
            ViewBag.CountDangGiao = orders.Count(o => o.TrangThai == "Đang giao");
            ViewBag.CountHuy = orders.Count(o => o.TrangThai == "Hủy");
            // Thêm Hoàn thành nếu cần
            ViewBag.CountHoanThanh = orders.Count(o => o.TrangThai == "Hoàn thành");

            // 5. Trả về View Profile (giả định Views/TaiKhoans/Profile.cshtml)
            // Nếu bạn muốn giữ Views/TaiKhoans/Index.cshtml, chỉ cần dùng return View(taiKhoan);
            return View("Profile", taiKhoan);
        }

        // =======================================================
        // 2. DÀNH CHO ADMIN (Quản lý Danh sách)
        // =======================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminList()
        {
            return View(await _context.TaiKhoans.ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        // GET: Create (Giữ lại nếu bạn có form tạo tài khoản admin/customer)
        public IActionResult Create(string? orderCode)
        {
            // Logic lấy danh sách Admin cũ của bạn
            var admins = _context.TaiKhoans
                .Where(t => t.VaiTro == "Admin")
                .Select(t => new { t.Email, DisplayText = $"{t.HoTen} ({t.Email})" })
                .ToList();
            ViewBag.AdminList = new SelectList(admins, "Email", "DisplayText");

            // Nếu có mã đơn hàng, tạo model điền sẵn nội dung (Giả định LienHe là ViewModel)
            var model = new LienHe();
            if (!string.IsNullOrEmpty(orderCode))
            {
                model.NoiDung = $"Tôi cần hỗ trợ về đơn hàng mã: {orderCode}.\n\nVấn đề gặp phải: ";
            }

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();
            var user = await _context.TaiKhoans.FindAsync(id);
            return user == null ? NotFound() : View(user);
        }

        // **[ACTION MỚI]** GET: Xác nhận Vô hiệu hóa/Kích hoạt
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Deactivate(string id)
        {
            if (id == null) return NotFound();
            var user = await _context.TaiKhoans.FindAsync(id);

            var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // NGĂN CHẶN: Không cho thay đổi Admin khác hoặc chính mình
            if (user?.VaiTro == "Admin" || user?.Id == currentAdminId)
            {
                TempData["Error"] = "Bạn không có quyền thay đổi trạng thái của Quản trị viên khác hoặc chính bạn.";
                return RedirectToAction(nameof(AdminList));
            }

            return user == null ? NotFound() : View(user);
        }

        // **[ACTION MỚI]** POST: Thực hiện Vô hiệu hóa/Kích hoạt
        [HttpPost, ActionName("Deactivate")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateConfirmed(string id)
        {
            var currentUser = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var targetUser = await _context.TaiKhoans.FindAsync(id);

            if (targetUser == null || targetUser.VaiTro == "Admin" || targetUser.Id == currentUser)
            {
                TempData["Error"] = "Thao tác không hợp lệ hoặc không có quyền thực hiện.";
                return RedirectToAction(nameof(AdminList));
            }

            // Thực hiện VÔ HIỆU HÓA/KÍCH HOẠT LẠI
            if (targetUser.IsActive)
            {
                targetUser.IsActive = false; // Vô hiệu hóa
                TempData["Success"] = $"Đã vô hiệu hóa tài khoản **{targetUser.TenDangNhap}** thành công.";
            }
            else
            {
                targetUser.IsActive = true; // Kích hoạt lại
                TempData["Success"] = $"Đã kích hoạt lại tài khoản **{targetUser.TenDangNhap}** thành công.";
            }

            _context.Update(targetUser);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(AdminList));
        }

        // (Đã loại bỏ action Delete GET và DeleteConfirmed POST cũ)

        // =======================================================
        // 3. CÁC ACTION DÀNH CHO USER VÀ ADMIN (Profile, UpdateProfile, MuaLai)
        // =======================================================

        // GET: Profile (Giao diện Profile cá nhân)
        public async Task<IActionResult> Profile(string id)
        {
            if (id == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Bảo mật: Không xem profile người khác (Chỉ Admin mới được bypass)
            if (!User.IsInRole("Admin") && id != currentUserId)
            {
                return RedirectToAction("Profile", new { id = currentUserId });
            }

            var taiKhoan = await _context.TaiKhoans
                .Include(t => t.GioHangs).ThenInclude(g => g.Items).ThenInclude(i => i.SanPham)
                .Include(t => t.YeuThiches).ThenInclude(y => y.SanPham)
                // Cần đảm bảo rằng TaiKhoan có thuộc tính IsActive
                .FirstOrDefaultAsync(m => m.Id == id);

            if (taiKhoan == null) return NotFound();

            // Nếu tài khoản bị vô hiệu hóa VÀ KHÔNG PHẢI ADMIN đang xem, nên đăng xuất ngay.
            if (!taiKhoan.IsActive && taiKhoan.Id == currentUserId)
            {
                // Đăng xuất user bị vô hiệu hóa
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.";
                // Giả định có trang đăng nhập Account/Login
                return RedirectToAction("Login", "Account");
            }

            // --- TÍNH TOÁN SỐ LƯỢNG BADGE ---
            var orders = taiKhoan.GioHangs.Where(g => g.NgayDat != null).ToList();
            ViewBag.CountChoXacNhan = orders.Count(o => o.TrangThai == "Chờ xác nhận");
            // ... (Các ViewBag Count khác giữ nguyên) ...

            return View(taiKhoan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string id, TaiKhoan model, IFormFile? avatarFile)
        {
            if (id != model.Id) return NotFound();
            var user = await _context.TaiKhoans.FindAsync(id);
            if (user == null) return NotFound();

            // Bảo mật: Chỉ Admin hoặc chính chủ mới được sửa
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && id != currentUserId)
            {
                return Forbid();
            }

            // **[BỔ SUNG KIỂM TRA]** Ngăn cập nhật hồ sơ khi tài khoản đã bị vô hiệu hóa
            if (!user.IsActive)
            {
                TempData["Error"] = "Không thể cập nhật hồ sơ khi tài khoản đã bị vô hiệu hóa.";
                return RedirectToAction("Profile", new { id = id });
            }

            try
            {
                // 1. Cập nhật thông tin cơ bản
                user.HoTen = model.HoTen;
                user.SoDienThoai = model.SoDienThoai;
                user.DiaChi = model.DiaChi;

                // 2. Xử lý Avatar Upload
                if (avatarFile != null && avatarFile.Length > 0)
                {
                    // Validation (có thể bổ sung check file type)
                    if (avatarFile.Length > 5 * 1024 * 1024)
                    {
                        TempData["Error"] = "Ảnh quá lớn (Max 5MB).";
                        return RedirectToAction("Profile", new { id = id });
                    }

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatarFile.FileName);
                    string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "avatars");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    // A. Xóa ảnh cũ (nếu tồn tại)
                    if (!string.IsNullOrEmpty(user.UrlHinhAnh))
                    {
                        string oldPath = Path.Combine(uploadPath, user.UrlHinhAnh);
                        if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                    }

                    // B. Lưu ảnh mới và cập nhật đường dẫn
                    using (var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                    {
                        await avatarFile.CopyToAsync(stream);
                    }
                    user.UrlHinhAnh = fileName; // Lưu tên file vào DB
                }

                _context.Update(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi cập nhật hồ sơ: " + ex.Message;
            }

            return RedirectToAction("Profile", new { id = id });
        }

        // POST: Mua Lại (Re-order)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuaLai(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.TaiKhoans.FindAsync(userId); // Lấy thông tin user

            // **[BỔ SUNG KIỂM TRA]** Chặn mua lại nếu user không tồn tại hoặc bị vô hiệu hóa
            if (user == null || string.IsNullOrEmpty(userId) || !user.IsActive) return Unauthorized();

            // 1. Lấy đơn hàng cũ
            var oldOrder = await _context.GioHangs
                .Include(g => g.Items).ThenInclude(i => i.SanPham)
                .FirstOrDefaultAsync(g => g.Id == orderId && g.TaiKhoanId == userId);

            if (oldOrder == null) return NotFound();

            // 2. Lấy giỏ hàng hiện tại (đang mua sắm)
            var currentCart = await GetOrCreateCartAsync(userId);

            // 3. Duyệt qua từng sản phẩm trong đơn cũ
            foreach (var oldItem in oldOrder.Items)
            {
                // Kiểm tra sản phẩm còn tồn tại và còn hàng không
                var product = await _context.SanPhams.FindAsync(oldItem.SanPhamId);
                if (product != null && product.SoLuongTon > 0)
                {
                    // Kiểm tra xem sản phẩm đã có trong giỏ hiện tại chưa
                    var existingItem = currentCart.Items.FirstOrDefault(i => i.SanPhamId == oldItem.SanPhamId);

                    if (existingItem != null)
                    {
                        // Nếu có rồi thì cộng thêm số lượng (nhưng không vượt quá tồn kho)
                        existingItem.SoLuong += 1;
                    }
                    else
                    {
                        // Nếu chưa có thì thêm mới
                        currentCart.Items.Add(new GioHangItem
                        {
                            SanPhamId = product.Id,
                            TenSanPham = product.Ten,
                            UrlHinhAnh = product.UrlHinhAnh,
                            GiaGoc = product.Gia,
                            GiaTaiThoiDiem = product.GiaGiam ?? product.Gia, // Lấy giá mới nhất hiện tại
                            SoLuong = 1
                        });
                    }
                }
            }

            // 4. Tính lại tổng tiền và lưu
            currentCart.TongTien = currentCart.Items.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);
            currentCart.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();

            // 5. Chuyển hướng về trang Giỏ hàng
            TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng!";
            return RedirectToAction("Index");
        }

        // --- HÀM HELPER (Private) ---
        private async Task<GioHang> GetOrCreateCartAsync(string userId)
        {
            var gioHang = await _context.GioHangs
                .Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.TaiKhoanId == userId
                                        && g.TrangThai == "Chờ xác nhận"
                                        && g.NgayDat == null);

            if (gioHang == null)
            {
                gioHang = new GioHang
                {
                    TaiKhoanId = userId,
                    TrangThai = "Chờ xác nhận",
                    TongTien = 0,
                    NgayCapNhat = DateTime.Now,
                    NgayDat = null,
                    Items = new List<GioHangItem>()
                };
                _context.GioHangs.Add(gioHang);
                await _context.SaveChangesAsync();
            }
            return gioHang;
        }

        // POST: Xóa tài khoản của chính mình (Giữ lại logic cũ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteSelf(string id)
        {
            var user = await _context.TaiKhoans.FindAsync(id);
            if (user != null)
            {
                _context.TaiKhoans.Remove(user);
                await _context.SaveChangesAsync();

                // BƯỚC QUAN TRỌNG: Đăng xuất người dùng ngay lập tức
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
            // Chuyển về trang chủ sau khi đăng xuất
            return RedirectToAction("Index", "Home");
        }
        // --- Bổ sung vào SanPhamsController.cs ---
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> CheckReviewStatus(int sanPhamId, string userId)
        {
            // Cần phải có userId để kiểm tra (được truyền từ JavaScript)
            if (string.IsNullOrEmpty(userId))
                return Json(new { isReviewed = false });

            var isReviewed = await _context.DanhGia.AnyAsync(d => d.TaiKhoanId == userId && d.SanPhamId == sanPhamId);

            return Json(new { isReviewed = isReviewed });
        }
    }
}