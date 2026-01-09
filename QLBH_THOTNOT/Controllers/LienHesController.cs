using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Security.Claims;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class LienHesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LienHesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: LienHes (Dành cho khách hàng - Xem lịch sử của mình)
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var myMessages = await _context.LienHes
                .Where(l => l.TaiKhoanId == userId)
                .OrderByDescending(l => l.NgayGui)
                .ToListAsync();

            return View(myMessages);
        }

        // GET: QuanLy (Dành cho Admin - Quản lý toàn bộ)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> QuanLy(string filterStatus, string search)
        {
            var query = _context.LienHes.Include(l => l.TaiKhoan).AsQueryable();

            // Lọc trạng thái
            if (!string.IsNullOrEmpty(filterStatus))
            {
                if (filterStatus == "Unreplied")
                    query = query.Where(l => string.IsNullOrEmpty(l.PhanHoi));
                else if (filterStatus == "Replied")
                    query = query.Where(l => !string.IsNullOrEmpty(l.PhanHoi));
            }

            // Tìm kiếm
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(l => l.Email.Contains(search) || l.NoiDung.Contains(search));
            }

            // Mặc định mới nhất lên đầu
            query = query.OrderByDescending(l => l.NgayGui);

            ViewData["CurrentFilter"] = filterStatus;
            ViewData["CurrentSearch"] = search;

            return View(await query.ToListAsync());
        }

        // GET: Create (Tạo mới liên hệ)
        // Nhận thêm orderCode và productId để auto-fill nội dung
        public async Task<IActionResult> Create(string? orderCode, int? productId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userEmail = User.FindFirstValue(ClaimTypes.Email);

            // Lấy danh sách Admin để khách chọn gửi (nếu muốn)
            var admins = await _context.TaiKhoans
                .Where(t => t.VaiTro == "Admin")
                .Select(t => new { t.Email, DisplayText = $"{t.HoTen} ({t.Email})" })
                .ToListAsync();
            ViewBag.AdminList = new SelectList(admins, "Email", "DisplayText");

            var model = new LienHe
            {
                Email = userEmail // Tự điền email của user đang đăng nhập
            };

            // 1. Nếu bấm từ Đơn hàng
            if (!string.IsNullOrEmpty(orderCode))
            {
                model.NoiDung = $"[Hỗ trợ đơn hàng: {orderCode}]\n\nTôi gặp vấn đề về đơn hàng này: ";
            }
            // 2. Nếu bấm từ Sản phẩm
            else if (productId.HasValue)
            {
                var sanPham = await _context.SanPhams.FindAsync(productId);
                if (sanPham != null)
                {
                    model.NoiDung = $"[Quan tâm sản phẩm: {sanPham.Ten} - Mã: {sanPham.Id}]\n\nTôi muốn được tư vấn thêm về sản phẩm này: ";
                }
            }

            return View(model);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Email,NoiDung")] LienHe lienHe, string SelectedAdminEmail)
        {
            if (ModelState.IsValid)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                lienHe.TaiKhoanId = userId;
                lienHe.NgayGui = DateTime.Now;

                // Nếu chọn Admin cụ thể -> Nối vào đầu nội dung
                if (!string.IsNullOrEmpty(SelectedAdminEmail))
                {
                    lienHe.NoiDung = $"[Gửi tới Admin: {SelectedAdminEmail}]\n" + lienHe.NoiDung;
                }

                _context.Add(lienHe);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã gửi yêu cầu thành công! Chúng tôi sẽ phản hồi sớm nhất.";
                return RedirectToAction(nameof(Index));
            }

            // Load lại list admin nếu lỗi
            var admins = await _context.TaiKhoans.Where(t => t.VaiTro == "Admin")
                 .Select(t => new { t.Email, DisplayText = $"{t.HoTen} ({t.Email})" }).ToListAsync();
            ViewBag.AdminList = new SelectList(admins, "Email", "DisplayText");

            return View(lienHe);
        }

        // GET: Reply (Admin xem để trả lời)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reply(int? id)
        {
            if (id == null) return NotFound();
            var lienHe = await _context.LienHes.Include(l => l.TaiKhoan).FirstOrDefaultAsync(m => m.Id == id);
            if (lienHe == null) return NotFound();
            return View(lienHe);
        }

        // POST: Reply (Admin trả lời xong quay về QuanLy)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(int id, string PhanHoi)
        {
            var lienHe = await _context.LienHes.FindAsync(id);
            if (lienHe == null) return NotFound();

            if (string.IsNullOrWhiteSpace(PhanHoi))
            {
                ModelState.AddModelError("PhanHoi", "Nội dung phản hồi không được để trống.");
                return View(lienHe);
            }

            lienHe.PhanHoi = PhanHoi;
            lienHe.NgayPhanHoi = DateTime.Now;

            _context.Update(lienHe);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã trả lời khách hàng.";
            return RedirectToAction(nameof(QuanLy));
        }

        // POST: DeleteReply (Xóa câu trả lời nếu sai)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReply(int id)
        {
            var lienHe = await _context.LienHes.FindAsync(id);
            if (lienHe == null) return NotFound();

            lienHe.PhanHoi = null;
            lienHe.NgayPhanHoi = null;

            _context.Update(lienHe);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Reply), new { id = id });
        }

        // GET: Delete (Xóa hẳn liên hệ)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var lienHe = await _context.LienHes.Include(l => l.TaiKhoan).FirstOrDefaultAsync(m => m.Id == id);
            if (lienHe == null) return NotFound();
            return View(lienHe);
        }

        // POST: Delete Confirmed
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lienHe = await _context.LienHes.FindAsync(id);
            if (lienHe != null)
            {
                _context.LienHes.Remove(lienHe);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(QuanLy));
        }
    }
}