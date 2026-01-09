using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models; // Đảm bảo bạn đã có các models GioHang, SanPham, etc.
using System.Security.Claims;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class DonHangController(ApplicationDbContext context) : Controller
    {
        private static readonly string[] _trangThaiHopLe =
        [
            "Chờ xác nhận",
            "Đã xác nhận",
            "Đang giao",
            "Hoàn thành",
            "Hủy"
        ];

        // GET: DonHang
        public async Task<IActionResult> Index(string? status) // Thêm tham số status
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            // 1. Query cơ bản
            var query = context.GioHangs
                .AsNoTracking()
                .Where(g => g.NgayDat != null);

            // 2. Phân quyền
            if (!isAdmin)
            {
                query = query.Where(g => g.TaiKhoanId == userId);
            }

            // 3. LỌC THEO TRẠNG THÁI 
            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                query = query.Where(g => g.TrangThai == status);
            }

            // 4. Select dữ liệu
            var donHangs = await query
                .OrderByDescending(g => g.NgayDat)
                .Select(g => new DonHangIndexViewModel
                {
                    Id = g.Id,
                    MaDonHang = "DH" + g.Id.ToString("D6"),
                    NgayDat = g.NgayDat!.Value,
                    TongTien = g.TongTien,
                    TrangThai = g.TrangThai ?? "Chờ xác nhận",
                    SoLuongSanPham = g.Items.Sum(i => i.SoLuong),
                    TenNguoiNhan = g.HoTenNguoiNhan ?? "Khách lẻ",
                    SoDienThoai = g.SoDienThoai ?? ""
                })
                .ToListAsync();

            // Truyền lại status để View biết đang chọn cái nào
            ViewData["CurrentStatus"] = status;

            return View(donHangs);
        }

        // GET: Details
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            var query = context.GioHangs
                .Include(g => g.Items)
                .AsNoTracking()
                .Where(g => g.Id == id && g.NgayDat != null);

            // Admin được xem chi tiết mọi đơn, User chỉ xem đơn của mình
            if (!isAdmin)
            {
                query = query.Where(g => g.TaiKhoanId == userId);
            }

            var donHang = await query.FirstOrDefaultAsync();

            if (donHang is null) return NotFound();

            var vm = new DonHangDetailViewModel
            {
                Id = donHang.Id,
                MaDonHang = "DH" + donHang.Id.ToString("D6"),
                NgayDat = donHang.NgayDat!.Value,
                TrangThai = donHang.TrangThai ?? "Chờ xác nhận",
                TongTien = donHang.TongTien,
                HoTenNguoiNhan = donHang.HoTenNguoiNhan ?? "Chưa có",
                SoDienThoai = donHang.SoDienThoai ?? "Chưa có",
                DiaChiGiaoHang = donHang.DiaChiGiaoHang ?? "Chưa có",
                PhuongThucGiaoHang = donHang.PhuongThucGiaoHang ?? "Chưa chọn",
                GhiChu = donHang.GhiChu,
                Items = donHang.Items.Select(i => new DonHangItemViewModel
                {
                    TenSanPham = i.TenSanPham ?? "Sản phẩm",
                    UrlHinhAnh = i.UrlHinhAnh,
                    SoLuong = i.SoLuong,
                    GiaTaiThoiDiem = i.GiaTaiThoiDiem
                }).ToList()
            };

            return View(vm);
        }

        // =========================================================================
        // ACTION HỦY ĐƠN HÀNG (CÓ HOÀN KHO)
        // =========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDonHang(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Tìm đơn hàng và bao gồm các item để hoàn kho
            var donHang = await context.GioHangs
                .Include(g => g.Items) // <-- RẤT QUAN TRỌNG ĐỂ LẤY SẢN PHẨM
                .FirstOrDefaultAsync(g => g.Id == id && g.TaiKhoanId == userId);

            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            // Chỉ cho phép hủy khi trạng thái là "Chờ xác nhận" và KHÔNG phải là "Hủy" hoặc "Hoàn thành"
            if (donHang.TrangThai == "Chờ xác nhận")
            {
                using var transaction = context.Database.BeginTransaction();
                try
                {
                    // 1. Cập nhật trạng thái đơn hàng
                    donHang.TrangThai = "Hủy";
                    donHang.NgayCapNhat = DateTime.Now;

                    // 2. Hoàn lại số lượng tồn kho
                    var sanPhamIds = donHang.Items.Select(i => i.SanPhamId).ToList();
                    var sanPhams = await context.SanPhams
                        .Where(s => sanPhamIds.Contains(s.Id))
                        .ToListAsync();

                    foreach (var item in donHang.Items)
                    {
                        var sp = sanPhams.FirstOrDefault(s => s.Id == item.SanPhamId);
                        if (sp != null)
                        {
                            sp.SoLuongTon += item.SoLuong; // Cộng lại số lượng
                            context.SanPhams.Update(sp);
                        }
                    }

                    await context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = "Đã hủy đơn hàng và hoàn kho thành công.";
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    // Log lỗi (nếu có logger)
                    TempData["Error"] = "Lỗi hệ thống khi hoàn kho: " + ex.Message;
                }
            }
            else
            {
                TempData["Error"] = "Không thể hủy đơn hàng này vì đã được xử lý/giao hàng.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================================================================
        // CÁC ACTIONS KHÁC
        // =========================================================================

        public async Task<IActionResult> QuanLyChiTiet(int? id)
        {
            // ... (Logic giữ nguyên)
            if (!id.HasValue) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            var query = context.GioHangs
                .Include(g => g.Items)
                .AsNoTracking()
                .Where(g => g.Id == id && g.NgayDat != null);

            // Admin được xem chi tiết mọi đơn, User chỉ xem đơn của mình
            if (!isAdmin)
            {
                query = query.Where(g => g.TaiKhoanId == userId);
            }

            var donHang = await query.FirstOrDefaultAsync();

            if (donHang is null) return NotFound();

            var vm = new DonHangDetailViewModel
            {
                Id = donHang.Id,
                MaDonHang = "DH" + donHang.Id.ToString("D6"),
                NgayDat = donHang.NgayDat!.Value,
                TrangThai = donHang.TrangThai ?? "Chờ xác nhận",
                TongTien = donHang.TongTien,
                HoTenNguoiNhan = donHang.HoTenNguoiNhan ?? "Chưa có",
                SoDienThoai = donHang.SoDienThoai ?? "Chưa có",
                DiaChiGiaoHang = donHang.DiaChiGiaoHang ?? "Chưa có",
                PhuongThucGiaoHang = donHang.PhuongThucGiaoHang ?? "Chưa chọn",
                GhiChu = donHang.GhiChu,
                Items = donHang.Items.Select(i => new DonHangItemViewModel
                {
                    TenSanPham = i.TenSanPham ?? "Sản phẩm",
                    UrlHinhAnh = i.UrlHinhAnh,
                    SoLuong = i.SoLuong,
                    GiaTaiThoiDiem = i.GiaTaiThoiDiem
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThai(int id, string trangThai)
        {
            var donHang = await context.GioHangs.Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.Id == id && g.NgayDat != null);

            if (donHang is null)
                return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });

            // 1. Không cho phép thay đổi trạng thái sau khi đã Hủy
            if (donHang.TrangThai == "Hủy")
            {
                return Json(new { success = false, message = "Đơn hàng này đã bị khách hàng hủy, không thể thay đổi trạng thái!" });
            }

            // 2. Kiểm tra trạng thái hợp lệ
            if (!_trangThaiHopLe.Contains(trangThai))
                return Json(new { success = false, message = "Trạng thái không hợp lệ!" });

            // 3. Xử lý logic hoàn kho nếu Admin đổi sang HỦY
            if (trangThai == "Hủy")
            {
                using var transaction = context.Database.BeginTransaction();
                try
                {
                    // Hoàn lại số lượng tồn kho
                    var sanPhamIds = donHang.Items.Select(i => i.SanPhamId).ToList();
                    var sanPhams = await context.SanPhams
                        .Where(s => sanPhamIds.Contains(s.Id))
                        .ToListAsync();

                    foreach (var item in donHang.Items)
                    {
                        var sp = sanPhams.FirstOrDefault(s => s.Id == item.SanPhamId);
                        if (sp != null)
                        {
                            sp.SoLuongTon += item.SoLuong;
                            context.SanPhams.Update(sp);
                        }
                    }

                    donHang.TrangThai = "Hủy";
                    donHang.NgayCapNhat = DateTime.Now;

                    await context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Json(new { success = true, message = $"Đã hủy đơn {donHang.MaDonHang} và hoàn kho thành công!" });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = "Lỗi hoàn kho khi hủy đơn: " + ex.Message });
                }
            }

            // 4. Cập nhật trạng thái thông thường
            donHang.TrangThai = trangThai;
            donHang.NgayCapNhat = DateTime.Now;

            await context.SaveChangesAsync();

            return Json(new { success = true, message = $"Đã cập nhật đơn DH{donHang.Id.ToString("D6")} thành {trangThai} thành công!" });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> QuanLy(string? status)
        {
            // ... (Logic giữ nguyên)
            var query = context.GioHangs
                .AsNoTracking()
                .Where(g => g.NgayDat != null);

            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                query = query.Where(g => g.TrangThai == status);
            }

            var donHangs = await query
                .OrderByDescending(g => g.NgayDat)
                .Select(g => new DonHangIndexViewModel
                {
                    Id = g.Id,
                    MaDonHang = "DH" + g.Id.ToString("D6"),
                    NgayDat = g.NgayDat!.Value,
                    TongTien = g.TongTien,
                    TrangThai = g.TrangThai ?? "Chờ xác nhận",
                    SoLuongSanPham = g.Items.Sum(i => i.SoLuong),
                    TenNguoiNhan = g.HoTenNguoiNhan ?? "Khách lẻ",
                    SoDienThoai = g.SoDienThoai ?? ""
                })
                .ToListAsync();

            ViewData["CurrentStatus"] = status;

            return View("QuanLy", donHangs);
        }

        // --- VIEW MODELS --- (Giữ nguyên)
        public class DonHangIndexViewModel
        {
            public int Id { get; set; }
            public string MaDonHang { get; set; } = null!;
            public DateTime NgayDat { get; set; }
            public decimal TongTien { get; set; }
            public string TrangThai { get; set; } = null!;
            public int SoLuongSanPham { get; set; }
            public string TenNguoiNhan { get; set; } = null!;
            public string SoDienThoai { get; set; } = null!;
        }

        public class DonHangDetailViewModel
        {
            public int Id { get; set; }
            public string MaDonHang { get; set; } = null!;
            public DateTime NgayDat { get; set; }
            public string TrangThai { get; set; } = null!;
            public decimal TongTien { get; set; }
            public string HoTenNguoiNhan { get; set; } = null!;
            public string SoDienThoai { get; set; } = null!;
            public string DiaChiGiaoHang { get; set; } = null!;
            public string PhuongThucGiaoHang { get; set; } = null!;
            public string? GhiChu { get; set; }
            public List<DonHangItemViewModel> Items { get; set; } = [];
        }

        public class DonHangItemViewModel
        {
            public string TenSanPham { get; set; } = null!;
            public string? UrlHinhAnh { get; set; }
            public int SoLuong { get; set; }
            public decimal GiaTaiThoiDiem { get; set; }
        }
    }
}