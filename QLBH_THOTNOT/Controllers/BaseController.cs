using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QLBH_THOTNOT.Data;
using System.Security.Claims;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize]
    public class BaseController(ApplicationDbContext context, ILogger<BaseController> logger) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly ILogger<BaseController> _logger = logger;

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                var gioHang = _context.GioHangs
                    .Include(g => g.Items)
                    .FirstOrDefault(g => g.TaiKhoanId == userId && g.TrangThai == "Chờ xác nhận" && g.NgayDat == null);

                ViewBag.CartCount = gioHang?.Items.Sum(i => i.SoLuong) ?? 0;
                LoggerExtensions.LogInformation(_logger, "Set ViewBag.CartCount to {Count} for user {UserId}", ViewBag.CartCount, userId);
            }
            else
            {
                ViewBag.CartCount = 0;
                LoggerExtensions.LogInformation(_logger, "No user logged in, set ViewBag.CartCount to 0");
            }
        }
    }
}