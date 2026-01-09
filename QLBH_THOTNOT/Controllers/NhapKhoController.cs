using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize(Roles = "Admin")] // Chỉ Admin mới được nhập kho
    public class NhapKhoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NhapKhoController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Xem lịch sử nhập kho (GET: /NhapKho)
        public async Task<IActionResult> Index()
        {
            var history = await _context.PhieuNhaps
                .Include(p => p.ChiTietPhieuNhaps) // Để đếm số lượng sản phẩm hiển thị ở Index
                .OrderByDescending(p => p.NgayNhap)
                .ToListAsync();
            return View(history);
        }

        // 2. Giao diện nhập hàng (GET: /NhapKho/Create)
        public IActionResult Create(int? productId)
        {
            // Lấy danh sách sản phẩm để chọn trong dropdown
            ViewBag.SanPhams = _context.SanPhams
                .Select(s => new { s.Id, s.Ten, s.SoLuongTon, s.UrlHinhAnh })
                .ToList();

            // Truyền ID sản phẩm (nếu bấm từ trang Sản phẩm sang)
            ViewBag.SelectedProductId = productId;

            return View();
        }

        // 3. Xử lý Lưu Phiếu Nhập (POST: /NhapKho/Create)
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PhieuNhapRequest request)
        {
            if (request.ChiTiets == null || !request.ChiTiets.Any())
                return Json(new { success = false, message = "Chưa chọn sản phẩm nào để nhập!" });

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                // A. Tạo Phiếu Nhập (Header)
                var phieuNhap = new PhieuNhap
                {
                    NgayNhap = DateTime.Now,
                    NguoiNhap = User.Identity?.Name ?? "Admin",
                    GhiChu = request.GhiChu,
                    TongTien = 0
                };
                _context.PhieuNhaps.Add(phieuNhap);
                await _context.SaveChangesAsync();

                decimal tongTienCalculated = 0;

                // B. Lưu chi tiết & Cập nhật kho
                foreach (var item in request.ChiTiets)
                {
                    var chiTiet = new ChiTietPhieuNhap
                    {
                        PhieuNhapId = phieuNhap.Id,
                        SanPhamId = item.SanPhamId,
                        SoLuongNhap = item.SoLuong,
                        GiaNhap = item.GiaNhap
                    };
                    _context.ChiTietPhieuNhaps.Add(chiTiet);

                    // Cập nhật tồn kho
                    var sanPham = await _context.SanPhams.FindAsync(item.SanPhamId);
                    if (sanPham != null)
                    {
                        sanPham.SoLuongTon += item.SoLuong;
                    }

                    tongTienCalculated += item.SoLuong * item.GiaNhap;
                }

                // C. Cập nhật tổng tiền
                phieuNhap.TongTien = tongTienCalculated;
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return Json(new { success = true, message = "Nhập kho thành công!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // 4. Xem chi tiết phiếu nhập (GET: /NhapKho/QuanLy/5)
        // Mình đã xóa hàm Details cũ để dùng hàm QuanLy này cho chuẩn
        public async Task<IActionResult> QuanLy()
        {
            var history = await _context.PhieuNhaps
                .Include(p => p.ChiTietPhieuNhaps)
                .OrderByDescending(p => p.NgayNhap)
                .ToListAsync();

            // TRẢ VỀ VIEW QuanLy.cshtml
            return View("QuanLy", history);
        }
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var phieuNhap = await _context.PhieuNhaps
                .AsNoTracking()
                .Include(p => p.ChiTietPhieuNhaps)
                    .ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (phieuNhap == null) return NotFound();

            // Trả về View ChiTiet.cshtml (Hóa đơn)
            return View("Details", phieuNhap);
        }
        public async Task<IActionResult> QuanLyChiTiet(int? id)
        {
            if (id == null) return NotFound();

            var phieuNhap = await _context.PhieuNhaps
                .AsNoTracking()
                .Include(p => p.ChiTietPhieuNhaps)
                    .ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (phieuNhap == null) return NotFound();

            // Trả về View ChiTiet.cshtml (Hóa đơn)
            return View("QuanLyChiTiet", phieuNhap);
        }
        // DTO Class
        public class PhieuNhapRequest
        {
            public string? GhiChu { get; set; }
            public List<ChiTietRequest> ChiTiets { get; set; } = new();
        }

        public class ChiTietRequest
        {
            public int SanPhamId { get; set; }
            public int SoLuong { get; set; }
            public decimal GiaNhap { get; set; }
        }
    }
}