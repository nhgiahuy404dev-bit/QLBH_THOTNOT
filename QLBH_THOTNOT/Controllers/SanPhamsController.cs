using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Security.Claims;

namespace QLBH_THOTNOT.Controllers
{
    public class SanPhamsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<SanPhamsController> _logger;

        public SanPhamsController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment, ILogger<SanPhamsController> logger)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        // ==========================================================
        // 1. DÀNH CHO KHÁCH HÀNG (CLIENT)
        // ==========================================================

        // GET: SanPhams (Trang mua hàng)
        [AllowAnonymous]
        public async Task<IActionResult> Index(
            int? thuongHieuId,
            int? danhMucId,
            string search,
            string sort,
            decimal? minPrice,
            decimal? maxPrice)
        {
            // 1. Lấy giá trần cho Slider
            decimal maxPriceInDb = 0;
            if (await _context.SanPhams.AnyAsync())
            {
                maxPriceInDb = await _context.SanPhams.MaxAsync(s => s.Gia);
            }
            ViewData["GlobalMaxPrice"] = maxPriceInDb + 5000000;

            // 2. Query lọc dữ liệu
            var query = _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (thuongHieuId.HasValue) query = query.Where(s => s.ThuongHieuId == thuongHieuId.Value);
            if (danhMucId.HasValue) query = query.Where(s => s.DanhMucId == danhMucId.Value);

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(s => s.Ten.ToLower().Contains(search) || s.MoTa.ToLower().Contains(search));
            }

            if (minPrice.HasValue) query = query.Where(s => (s.GiaGiam ?? s.Gia) >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(s => (s.GiaGiam ?? s.Gia) <= maxPrice.Value);

            // Sắp xếp
            query = sort switch
            {
                "price_asc" => query.OrderBy(s => s.GiaGiam ?? s.Gia),
                "price_desc" => query.OrderByDescending(s => s.GiaGiam ?? s.Gia),
                "name_asc" => query.OrderBy(s => s.Ten),
                "newest" => query.OrderByDescending(s => s.Id),
                "best_selling" => query.OrderByDescending(s => s.LaBanChay),
                _ => query.OrderByDescending(s => s.LaSanPhamMoi).ThenByDescending(s => s.Id)
            };

            var sanPhams = await query.ToListAsync();

            // 3. Logic Yêu thích & Giỏ hàng (Chỉ hiển thị số lượng, không xử lý logic thêm bớt ở đây)
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    var favorites = await _context.YeuThiches
                        .Where(y => y.TaiKhoanId == userId)
                        .Select(y => y.SanPhamId)
                        .ToListAsync();
                    ViewData["Favorites"] = favorites;

                    var cartCount = await _context.GioHangItems
                        .Where(gi => gi.GioHang.TaiKhoanId == userId
                                     && gi.GioHang.TrangThai == "Chờ xác nhận"
                                     && gi.GioHang.NgayDat == null)
                        .SumAsync(gi => (int?)gi.SoLuong) ?? 0;
                    ViewData["CartCount"] = cartCount;
                }
            }

            // Truyền dữ liệu view
            ViewData["ThuongHieuId"] = thuongHieuId;
            ViewData["DanhMucId"] = danhMucId;
            ViewData["Search"] = search;
            ViewData["Sort"] = sort;
            ViewData["MinPrice"] = minPrice;
            ViewData["MaxPrice"] = maxPrice;

            return View(sanPhams);
        }

        // GET: Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var sanPham = await _context.SanPhams
                .Include(s => s.ThuongHieu).Include(s => s.DanhMuc)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (sanPham == null) return NotFound();

            // Lấy đánh giá
            var reviews = await _context.DanhGia.Include(d => d.TaiKhoan)
                .Where(d => d.SanPhamId == id).OrderByDescending(d => d.NgayDanhGia).ToListAsync();
            ViewData["Reviews"] = reviews;

            // Check quyền Review & Yêu thích 
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                ViewData["IsFavorite"] = await _context.YeuThiches.AnyAsync(y => y.TaiKhoanId == userId && y.SanPhamId == id);

                // Kiểm tra điều kiện: Đã mua hàng VÀ trạng thái Hoàn thành
                ViewData["CanReview"] = await _context.GioHangs.AnyAsync(
                    g => g.TaiKhoanId == userId
                    && g.TrangThai == "Hoàn thành"
                    && g.Items.Any(i => i.SanPhamId == id.Value));
            }

            sanPham.LuotXem++;
            await _context.SaveChangesAsync();

            return View(sanPham);
        }

        // ==========================================================
        // 2. DÀNH CHO ADMIN (QUẢN LÝ)
        // ==========================================================

        // GET: QuanLy (Trang quản lý dạng bảng)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> QuanLy()
        {
            var sanPhams = await _context.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ThuongHieu)
                .OrderByDescending(s => s.Id)
                .ToListAsync();

            return View(sanPhams); // Sẽ trả về view Views/SanPhams/QuanLy.cshtml
        }

        // GET: Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns(null);
            return View(new SanPham { SoLuongTon = 0, LuotXem = 0 });
        }

        // POST: Create (Có Transaction nhập kho)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(SanPham sanPham, IFormFile? newImage, int SoLuongBanDau = 0, decimal GiaNhapBanDau = 0)
        {
            ModelState.Remove("UrlHinhAnh");

            // Tính giá giảm
            if (sanPham.GiamPhanTram.HasValue && sanPham.GiamPhanTram > 0 && sanPham.Gia > 0)
            {
                var giam = sanPham.Gia * (decimal)(sanPham.GiamPhanTram.Value / 100.0);
                sanPham.GiaGiam = (giam >= sanPham.Gia) ? null : giam;
            }
            else { sanPham.GiaGiam = null; }

            if (newImage == null || newImage.Length == 0)
                ModelState.AddModelError("newImage", "Vui lòng chọn hình ảnh.");

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(sanPham);
                return View(sanPham);
            }

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                // 1. Upload Ảnh
                if (newImage != null && newImage.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(newImage.FileName);
                    var uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images/SanPham");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    using (var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                    {
                        await newImage.CopyToAsync(stream);
                    }
                    sanPham.UrlHinhAnh = "/images/SanPham/" + fileName;
                }

                // 2. Lưu Sản phẩm
                sanPham.LuotXem = 0;
                sanPham.SoLuongTon = 0;
                _context.SanPhams.Add(sanPham);
                await _context.SaveChangesAsync();

                // 3. Nhập kho lần đầu (nếu có)
                if (SoLuongBanDau > 0)
                {
                    var phieuNhap = new PhieuNhap
                    {
                        NgayNhap = DateTime.Now,
                        NguoiNhap = User.Identity?.Name ?? "Admin",
                        GhiChu = $"Nhập kho khởi tạo: {sanPham.Ten}",
                        TongTien = 0
                    };
                    _context.PhieuNhaps.Add(phieuNhap);
                    await _context.SaveChangesAsync();

                    var chiTiet = new ChiTietPhieuNhap
                    {
                        PhieuNhapId = phieuNhap.Id,
                        SanPhamId = sanPham.Id,
                        SoLuongNhap = SoLuongBanDau,
                        GiaNhap = GiaNhapBanDau
                    };
                    _context.ChiTietPhieuNhaps.Add(chiTiet);

                    phieuNhap.TongTien = SoLuongBanDau * GiaNhapBanDau;
                    sanPham.SoLuongTon = SoLuongBanDau;

                    _context.Update(sanPham);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                TempData["Success"] = "Thêm sản phẩm thành công!";
                return RedirectToAction(nameof(QuanLy)); // Quay về trang quản lý
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi tạo sản phẩm");
                ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                await PopulateDropdowns(sanPham);
                return View(sanPham);
            }
        }

        // GET: Edit
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue) return NotFound();
            var sanPham = await _context.SanPhams.FindAsync(id);
            if (sanPham == null) return NotFound();
            await PopulateDropdowns(sanPham);
            return View(sanPham);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, SanPham sanPham, IFormFile? newImage)
        {
            if (id != sanPham.Id) return NotFound();
            ModelState.Remove("UrlHinhAnh");

            if (sanPham.GiamPhanTram.HasValue && sanPham.GiamPhanTram > 0 && sanPham.Gia > 0)
            {
                var giam = sanPham.Gia * (decimal)(sanPham.GiamPhanTram.Value / 100.0);
                sanPham.GiaGiam = (giam >= sanPham.Gia) ? null : giam;
            }
            else { sanPham.GiaGiam = null; }

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(sanPham);
                return View(sanPham);
            }

            try
            {
                var oldProd = await _context.SanPhams.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

                if (newImage != null && newImage.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(newImage.FileName);
                    var uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images/SanPham");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    if (oldProd != null && !string.IsNullOrEmpty(oldProd.UrlHinhAnh))
                    {
                        var oldFile = Path.Combine(_webHostEnvironment.WebRootPath, oldProd.UrlHinhAnh.TrimStart('/'));
                        if (System.IO.File.Exists(oldFile)) System.IO.File.Delete(oldFile);
                    }

                    using (var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                    {
                        await newImage.CopyToAsync(stream);
                    }
                    sanPham.UrlHinhAnh = "/images/SanPham/" + fileName;
                }
                else
                {
                    sanPham.UrlHinhAnh = oldProd?.UrlHinhAnh;
                }

                _context.Update(sanPham);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Cập nhật thành công!";
                return RedirectToAction(nameof(QuanLy)); // Quay về trang quản lý
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi sửa sản phẩm");
                ModelState.AddModelError("", "Lỗi khi lưu.");
                await PopulateDropdowns(sanPham);
                return View(sanPham);
            }
        }

        // GET: Delete
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var sanPham = await _context.SanPhams
                .Include(s => s.ThuongHieu)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (sanPham == null) return NotFound();
            return View(sanPham);
        }

        // POST: Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var sanPham = await _context.SanPhams.FindAsync(id);
            if (sanPham != null)
            {
                if (!string.IsNullOrEmpty(sanPham.UrlHinhAnh))
                {
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, sanPham.UrlHinhAnh.TrimStart('/'));
                    if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
                }
                _context.SanPhams.Remove(sanPham);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(QuanLy));
        }

        // ==========================================================
        // 3. API AJAX (YÊU THÍCH, GIỎ HÀNG, REVIEW) - Dùng chung
        // ==========================================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(
                AddToCartRequest request,
                int? thuongHieuId,
                int? danhMucId,
                string? ReturnUrl)
        {
            if (request?.SanPhamId <= 0 || request.Quantity <= 0)
            {
                TempData["Error"] = "Dữ liệu không hợp lệ.";
                return RedirectToAction("Index", new { thuongHieuId, danhMucId });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var sanPham = await _context.SanPhams.FindAsync(request.SanPhamId);
            if (sanPham == null) { TempData["Error"] = "Sản phẩm không tồn tại."; return RedirectToAction("Index"); }

            if (sanPham.SoLuongTon < request.Quantity)
            {
                TempData["Error"] = "Số lượng tồn kho không đủ.";
                return RedirectToAction("Index");
            }

            // --- THỰC HIỆN LOGIC THÊM GIỎ HÀNG ---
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
            TempData["Success"] = $"Đã thêm \"{sanPham.Ten}\" vào giỏ hàng!";
            gioHang.TongTien = gioHang.Items.Sum(i => i.SoLuong * i.GiaTaiThoiDiem);
            gioHang.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();
            // ---------------------------------------
            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
    {
        return Redirect(ReturnUrl); // Quay lại trang chi tiết sản phẩm
    }
           
            return RedirectToAction("Index", new { thuongHieuId, danhMucId });
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> AddYeuThich([FromBody] YeuThichRequest request)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            if (await _context.YeuThiches.AnyAsync(y => y.TaiKhoanId == userId && y.SanPhamId == request.SanPhamId))
                return BadRequest(new { error = "Đã có trong yêu thích." });

            _context.YeuThiches.Add(new YeuThich { TaiKhoanId = userId, SanPhamId = request.SanPhamId });
            await _context.SaveChangesAsync();
            return Ok(new { message = "Đã thêm vào yêu thích." });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> RemoveYeuThich([FromBody] YeuThichRequest request)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var item = await _context.YeuThiches.FirstOrDefaultAsync(y => y.TaiKhoanId == userId && y.SanPhamId == request.SanPhamId);
            if (item != null)
            {
                _context.YeuThiches.Remove(item);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Đã xóa khỏi yêu thích." });
            }
            return BadRequest(new { error = "Không tìm thấy." });
        }
        private async Task<GioHang> GetOrCreateCartAsync(string userId)
        {
            var gioHang = await _context.GioHangs.Include(g => g.Items)
               .FirstOrDefaultAsync(g => g.TaiKhoanId == userId && g.TrangThai == "Chờ xác nhận" && g.NgayDat == null);

            if (gioHang == null)
            {
                gioHang = new GioHang { TaiKhoanId = userId, TrangThai = "Chờ xác nhận", TongTien = 0, NgayCapNhat = DateTime.Now, NgayDat = null, Items = new List<GioHangItem>() };
                _context.GioHangs.Add(gioHang);
                await _context.SaveChangesAsync();
            }
            return gioHang;
        }


        // QLBH_THOTNOT.Controllers/SanPhamsController.cs

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int sanPhamId, int diem, string binhLuan)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // 1. Kiểm tra quyền đánh giá (đã mua và hoàn thành)
            var daMuaVaHoanThanh = await _context.GioHangs.AnyAsync(
                g => g.TaiKhoanId == userId
                && g.TrangThai == "Hoàn thành"
                && g.Items.Any(i => i.SanPhamId == sanPhamId)
            );

            if (!daMuaVaHoanThanh)
            {
                TempData["ReviewMessage"] = "Bạn phải mua hàng và đơn hàng phải ở trạng thái HOÀN THÀNH mới được đánh giá!";
                return RedirectToAction("Details", new { id = sanPhamId });
            }

            // 2. Kiểm tra/Tìm đánh giá cũ (cho phép cập nhật)
            var existingReview = await _context.DanhGia
                .FirstOrDefaultAsync(d => d.TaiKhoanId == userId && d.SanPhamId == sanPhamId);

            if (existingReview != null)
            {
                // === CẬP NHẬT ĐÁNH GIÁ HIỆN TẠI ===
                existingReview.Diem = diem;
                existingReview.BinhLuan = binhLuan;
                existingReview.NgayDanhGia = DateTime.Now;
                _context.DanhGia.Update(existingReview);
                await _context.SaveChangesAsync();

                TempData["ReviewMessage"] = "Đánh giá của bạn đã được cập nhật thành công!";
            }
            else
            {
                // === THÊM ĐÁNH GIÁ MỚI ===
                // Chỉ cho phép thêm mới nếu chưa có đánh giá cũ
                _context.DanhGia.Add(new DanhGium
                {
                    SanPhamId = sanPhamId,
                    TaiKhoanId = userId,
                    Diem = diem,
                    BinhLuan = binhLuan,
                    NgayDanhGia = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["ReviewMessage"] = "Cảm ơn đánh giá của bạn!";
            }

            return RedirectToAction("Details", new { id = sanPhamId });
        }

        // Helper
        private async Task PopulateDropdowns(SanPham? sanPham)
        {
            ViewBag.ThuongHieuId = new SelectList(await _context.ThuongHieus.OrderBy(t => t.Ten).ToListAsync(), "Id", "Ten", sanPham?.ThuongHieuId);
            ViewBag.DanhMucId = new SelectList(await _context.DanhMucs.OrderBy(d => d.Ten).ToListAsync(), "Id", "Ten", sanPham?.DanhMucId);
        }
    }

    public class YeuThichRequest { public int SanPhamId { get; set; } }
    public class AddToCartRequest { public int SanPhamId { get; set; } public int Quantity { get; set; } = 1; }
}