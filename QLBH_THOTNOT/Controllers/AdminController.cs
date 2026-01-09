using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLBH_THOTNOT.Data;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Index (Sảnh chờ)
        public IActionResult Index()
        {
            // Lấy vài số liệu sơ bộ để hiện Badge thông báo (nếu cần)
            ViewBag.PendingOrders = _context.GioHangs.Count(g => g.TrangThai == "Chờ xác nhận");
            ViewBag.LowStockProducts = _context.SanPhams.Count(s => s.SoLuongTon < 5);

            return View();
        }
    }
}