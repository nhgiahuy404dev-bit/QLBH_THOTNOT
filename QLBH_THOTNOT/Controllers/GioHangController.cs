using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Security.Claims;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class GioHangController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<GioHangController> _logger;

        public GioHangController(ApplicationDbContext context, ILogger<GioHangController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Giỏ hàng
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var gioHang = await GetOrCreateCartAsync(userId);
            return View(gioHang);
        }

        // POST: Thêm vào giỏ (AJAX)
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            if (request == null || request.SanPhamId <= 0 || request.Quantity <= 0)
                return BadRequest(new { error = "Dữ liệu không hợp lệ." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var sanPham = await _context.SanPhams.FindAsync(request.SanPhamId);
            if (sanPham == null) return NotFound(new { error = "Sản phẩm không tồn tại." });
            if (sanPham.SoLuongTon < request.Quantity)
                return BadRequest(new { error = "Số lượng tồn kho không đủ." });

            var gioHang = await GetOrCreateCartAsync(userId);

            var item = gioHang.Items.FirstOrDefault(i => i.SanPhamId == request.SanPhamId);
            if (item != null)
            {
                item.SoLuong += request.Quantity;
                item.GiaTaiThoiDiem = sanPham.GiaGiam ?? sanPham.Gia;
                item.TenSanPham = sanPham.Ten;
                item.UrlHinhAnh = sanPham.UrlHinhAnh;
            }
            else
            {
                gioHang.Items.Add(new GioHangItem
                {
                    SanPhamId = request.SanPhamId,
                    TenSanPham = sanPham.Ten,
                    UrlHinhAnh = sanPham.UrlHinhAnh,
                    GiaGoc = sanPham.Gia,
                    GiaTaiThoiDiem = sanPham.GiaGiam ?? sanPham.Gia,
                    SoLuong = request.Quantity
                });
            }

            gioHang.TongTien = gioHang.Items.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);
            gioHang.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Đã thêm vào giỏ hàng!", tongTien = gioHang.TongTien });
        }

        // POST: Cập nhật số lượng
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            if (request == null || request.GioHangItemId <= 0 || request.Quantity <= 0)
                return BadRequest(new { error = "Dữ liệu không hợp lệ." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var item = await _context.GioHangItems
                .Include(i => i.GioHang).Include(i => i.SanPham)
                .FirstOrDefaultAsync(i => i.Id == request.GioHangItemId && i.GioHang.TaiKhoanId == userId);

            if (item == null) return NotFound(new { error = "Không tìm thấy sản phẩm." });
            if (item.SanPham.SoLuongTon < request.Quantity)
                return BadRequest(new { error = "Số lượng tồn kho không đủ." });

            item.SoLuong = request.Quantity;
            item.GioHang.TongTien = item.GioHang.Items.Sum(x => x.SoLuong * x.GiaTaiThoiDiem);
            item.GioHang.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Đã cập nhật số lượng.", tongTien = item.GioHang.TongTien });
        }

        // POST: Xóa khỏi giỏ
        [HttpPost]
        public async Task<IActionResult> RemoveFromCart([FromBody] RemoveFromCartRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var item = await _context.GioHangItems
                .Include(i => i.GioHang)
                .FirstOrDefaultAsync(i => i.Id == request.GioHangItemId && i.GioHang.TaiKhoanId == userId);

            if (item == null) return NotFound(new { error = "Không tìm thấy sản phẩm." });

            _context.GioHangItems.Remove(item);
            await _context.SaveChangesAsync();

            var gioHang = await _context.GioHangs.Include(g => g.Items).FirstOrDefaultAsync(g => g.Id == item.GioHangId);
            if (gioHang != null)
            {
                gioHang.TongTien = gioHang.Items.Any() ? gioHang.Items.Sum(x => x.SoLuong * x.GiaTaiThoiDiem) : 0;
                gioHang.NgayCapNhat = DateTime.Now;
                await _context.SaveChangesAsync();
                return Ok(new { message = "Đã xóa sản phẩm.", tongTien = gioHang.TongTien });
            }
            return Ok(new { message = "Đã xóa sản phẩm.", tongTien = 0 });
        }

        // GET: Số lượng trong giỏ (Hiển thị trên menu)
        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Json(new { count = 0 });

            var gioHang = await _context.GioHangs
                .Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.TaiKhoanId == userId && g.TrangThai == "Chờ xác nhận" && g.NgayDat == null);

            var count = gioHang?.Items.Sum(i => i.SoLuong) ?? 0;
            return Json(new { count });
        }

        // GET: Checkout
        public async Task<IActionResult> Checkout()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var gioHang = await GetOrCreateCartAsync(userId);
            if (!gioHang.Items.Any())
            {
                TempData["Error"] = "Giỏ hàng trống!";
                return RedirectToAction("Index");
            }

            var taiKhoan = await _context.TaiKhoans.FindAsync(userId);
            var vm = new CheckoutViewModel
            {
                GioHang = gioHang,
                HoTen = taiKhoan?.HoTen ?? "",
                SoDienThoai = taiKhoan?.SoDienThoai ?? "",
                DiaChi = taiKhoan?.DiaChi ?? "",
                PhuongThucGiaoHang = ""
            };
            return View(vm);
        }

        // POST: Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            ModelState.Remove("GioHang.TaiKhoanId");
            ModelState.Remove("GioHang.TaiKhoan");
            ModelState.Remove("GioHang.Items");
            ModelState.Remove("GioHang.TrangThai");

            if (!ModelState.IsValid)
            {
                model.GioHang = await GetOrCreateCartAsync(userId);
                return View(model);
            }

            try
            {
                var gioHang = await _context.GioHangs
                    .Include(g => g.Items).ThenInclude(i => i.SanPham)
                    .FirstOrDefaultAsync(g => g.TaiKhoanId == userId && g.TrangThai == "Chờ xác nhận" && g.NgayDat == null);

                if (gioHang == null || !gioHang.Items.Any())
                {
                    TempData["Error"] = "Giỏ hàng trống!";
                    return RedirectToAction("Index");
                }

                foreach (var item in gioHang.Items)
                {
                    if (item.SanPham == null || item.SanPham.SoLuongTon < item.SoLuong)
                    {
                        TempData["Error"] = $"Sản phẩm \"{item.TenSanPham}\" không đủ hàng!";
                        return RedirectToAction("Checkout");
                    }
                }

                // Chốt đơn
                gioHang.NgayDat = DateTime.Now;
                gioHang.TrangThai = "Chờ xác nhận";
                gioHang.HoTenNguoiNhan = model.HoTen;
                gioHang.SoDienThoai = model.SoDienThoai;
                gioHang.DiaChiGiaoHang = model.DiaChi;
                gioHang.PhuongThucGiaoHang = model.PhuongThucGiaoHang;
                gioHang.GhiChu = model.GhiChu;

                // Trừ tồn kho
                foreach (var item in gioHang.Items)
                {
                    item.SanPham!.SoLuongTon -= item.SoLuong;
                    item.SanPham.LaBanChay = true;
                }

                // Cập nhật thông tin User
                var taiKhoan = await _context.TaiKhoans.FindAsync(userId);
                if (taiKhoan != null)
                {
                    if (string.IsNullOrEmpty(taiKhoan.HoTen)) taiKhoan.HoTen = model.HoTen;
                    if (string.IsNullOrEmpty(taiKhoan.SoDienThoai)) taiKhoan.SoDienThoai = model.SoDienThoai;
                    if (string.IsNullOrEmpty(taiKhoan.DiaChi)) taiKhoan.DiaChi = model.DiaChi;
                }

                // Tạo giỏ mới
                var gioHangMoi = new GioHang
                {
                    TaiKhoanId = userId,
                    TrangThai = "Chờ xác nhận",
                    TongTien = 0,
                    NgayCapNhat = DateTime.Now,
                    Items = new List<GioHangItem>()
                };
                _context.GioHangs.Add(gioHangMoi);
                await _context.SaveChangesAsync();

                return RedirectToAction("ThanhCong", new { id = gioHang.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi checkout");
                TempData["Error"] = "Lỗi đặt hàng: " + ex.Message;
                model.GioHang = await GetOrCreateCartAsync(userId);
                return View(model);
            }
        }

        // POST: Mua Lại (Re-order)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuaLai(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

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
                var product = await _context.SanPhams.FindAsync(oldItem.SanPhamId);
                if (product != null && product.SoLuongTon > 0)
                {
                    var existingItem = currentCart.Items.FirstOrDefault(i => i.SanPhamId == oldItem.SanPhamId);
                    if (existingItem != null)
                    {
                        existingItem.SoLuong += 1;
                    }
                    else
                    {
                        currentCart.Items.Add(new GioHangItem
                        {
                            SanPhamId = product.Id,
                            TenSanPham = product.Ten,
                            UrlHinhAnh = product.UrlHinhAnh,
                            GiaGoc = product.Gia,
                            GiaTaiThoiDiem = product.GiaGiam ?? product.Gia,
                            SoLuong = 1
                        });
                    }
                }
            }

            // 4. Tính lại tổng tiền và lưu
            currentCart.TongTien = currentCart.Items.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);
            currentCart.NgayCapNhat = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> ThanhCong(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var donHang = await _context.GioHangs
                .Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.Id == id && g.NgayDat != null && g.TaiKhoanId == userId);

            if (donHang == null) return NotFound();
            return View(donHang);
        }

        public async Task<IActionResult> InDonHang(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var donHang = await _context.GioHangs
                .Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.Id == id && g.NgayDat != null && g.TaiKhoanId == userId);

            if (donHang == null) return NotFound();
            return View(donHang);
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
    }
}