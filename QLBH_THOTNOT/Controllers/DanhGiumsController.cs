using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class DanhGiumsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DanhGiumsController(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ==========================================================
        // ACTION: REVIEWORDER (Hiển thị danh sách sản phẩm cần đánh giá)
        // Dùng View: Views/DanhGiums/ReviewOrder.cshtml (Model: IEnumerable<GioHangItem>)
        // ==========================================================
        public async Task<IActionResult> ReviewOrder(int? orderId)
        {
            if (!orderId.HasValue)
            {
                TempData["Error"] = "Mã đơn hàng không hợp lệ.";
                return RedirectToAction("Index", "TaiKhoan");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Kiểm tra: Đơn hàng có tồn tại, thuộc về user này, và đã hoàn thành chưa.
            var order = await _context.GioHangs
                .AsNoTracking()
                .Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.Id == orderId.Value &&
                                          g.TaiKhoanId == userId &&
                                          g.TrangThai == "Hoàn thành");

            if (order == null)
            {
                TempData["Error"] = "Đơn hàng không tồn tại hoặc chưa hoàn thành.";
                return RedirectToAction("Index", "TaiKhoan");
            }

            // Lấy các GioHangItem mà người dùng CHƯA đánh giá
            var itemsToReview = order.Items
                .Where(item => !_context.DanhGia.Any(d => d.SanPhamId == item.SanPhamId && d.TaiKhoanId == userId))
                .ToList();

            // QUAN TRỌNG: Gán lại GioHang cho từng item
            foreach (var item in itemsToReview)
            {
                item.GioHang = order;
            }

            return View(itemsToReview);
        }

        // ==========================================================
        // ACTION: CREATE (Form nhập điểm đánh giá)
        // Dùng View: Views/DanhGiums/SubmitReview.cshtml (Model: DanhGium)
        // ==========================================================

        // GET: DanhGiums/Create?sanPhamId=123&orderId=5
        public IActionResult Create(int? sanPhamId, int? orderId)
        {
            if (!sanPhamId.HasValue) return BadRequest();

            var sanPham = _context.SanPhams.AsNoTracking().FirstOrDefault(s => s.Id == sanPhamId.Value);
            if (sanPham == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var existingReview = _context.DanhGia
                .AsNoTracking()
                .FirstOrDefault(d => d.TaiKhoanId == userId && d.SanPhamId == sanPhamId);

            if (existingReview != null)
            {
                TempData["Info"] = "Bạn đã đánh giá sản phẩm này. Nếu muốn thay đổi, hãy tìm đánh giá đã có để Sửa!";
                if (orderId.HasValue)
                {
                    return RedirectToAction("ReviewOrder", "DanhGiums", new { orderId = orderId });
                }
                return RedirectToAction("Details", "SanPhams", new { id = sanPhamId });
            }

            ViewData["CurrentSanPhamId"] = sanPhamId.Value;
            ViewData["SanPhamName"] = sanPham.Ten;
            ViewData["CurrentOrderId"] = orderId;

            // QUAN TRỌNG: Trả về tên View mới
            return View("SubmitReview", new DanhGium
            {
                SanPhamId = sanPhamId.Value,
                TaiKhoanId = userId,
                Diem = 0,
            });
        }

        // POST: DanhGiums/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("SanPhamId,TaiKhoanId,Diem,BinhLuan")] DanhGium danhGium, int? orderId)
        {
            // Tải lại thông tin cần thiết nếu ModelState không hợp lệ
            var sanPham = _context.SanPhams.AsNoTracking().FirstOrDefault(s => s.Id == danhGium.SanPhamId);
            ViewData["CurrentSanPhamId"] = danhGium.SanPhamId;
            ViewData["SanPhamName"] = sanPham?.Ten ?? "Sản phẩm không xác định";
            ViewData["CurrentOrderId"] = orderId;

            if (string.IsNullOrEmpty(danhGium.TaiKhoanId) || danhGium.Diem < 1 || danhGium.Diem > 5)
            {
                ModelState.AddModelError(string.Empty, "Vui lòng chọn Điểm đánh giá (1-5 sao).");
            }

            var existingReview = await _context.DanhGia
                 .AnyAsync(d => d.TaiKhoanId == danhGium.TaiKhoanId && d.SanPhamId == danhGium.SanPhamId);

            if (existingReview)
            {
                ModelState.AddModelError(string.Empty, "Bạn đã đánh giá sản phẩm này. Vui lòng chọn sửa đánh giá.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    danhGium.NgayDanhGia = DateTime.Now;
                    _context.Add(danhGium);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Đánh giá của bạn đã được gửi thành công!";

                    if (orderId.HasValue)
                    {
                        return RedirectToAction("ReviewOrder", "DanhGiums", new { orderId = orderId });
                    }

                    return RedirectToAction("Details", "SanPhams", new { id = danhGium.SanPhamId });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Lỗi hệ thống khi lưu đánh giá: " + ex.Message);
                    // QUAN TRỌNG: Chỉ định View là tên mới
                    return View("SubmitReview", danhGium);
                }
            }

            // QUAN TRỌNG: Nếu có lỗi (ModelState không hợp lệ), chỉ định View là tên mới
            return View("SubmitReview", danhGium);
        }
    }
}