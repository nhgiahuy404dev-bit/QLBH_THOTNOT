using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using QLBH_THOTNOT.Models.ViewModels;

namespace QLBH_THOTNOT.Controllers
{
    public class KhuyenMaisController : Controller
    {
        private readonly ApplicationDbContext _context;
        public KhuyenMaisController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index(int? thuongHieuId, int? danhMucId, string sort)
        {
            var vm = new KhuyenMaiViewModel
            {
                ThuongHieus = await _context.ThuongHieus.OrderBy(t => t.Ten).ToListAsync(),
                DanhMucs = await _context.DanhMucs.ToListAsync(),
                ThuongHieuId = thuongHieuId,
                DanhMucId = danhMucId,
                Sort = sort ?? ""
            };
            vm.SanPhams = await GetKhuyenMaiSanPham(thuongHieuId, danhMucId, sort);
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Filter(int? thuongHieuId, int? danhMucId, string sort)
        {
            var sanPhams = await GetKhuyenMaiSanPham(thuongHieuId, danhMucId, sort);
            return PartialView("_KhuyenMaiSanPhamList", sanPhams);
        }

        private async Task<List<SanPham>> GetKhuyenMaiSanPham(int? thuongHieuId, int? danhMucId, string sort)
        {
            var query = _context.SanPhams
                .Include(s => s.ThuongHieu)
                .Include(s => s.DanhMuc)
                .Where(s => s.GiaGiam.HasValue && s.GiaGiam < s.Gia && s.SoLuongTon > 0) // Chỉ lấy sp giảm giá & còn hàng
                .AsQueryable();

            if (thuongHieuId.HasValue) query = query.Where(s => s.ThuongHieuId == thuongHieuId.Value);
            if (danhMucId.HasValue) query = query.Where(s => s.DanhMucId == danhMucId.Value);

            query = sort switch
            {
                "giamnhieu" => query.OrderByDescending(s => (s.Gia - s.GiaGiam) / (decimal)s.Gia),
                "giamit" => query.OrderBy(s => (s.Gia - s.GiaGiam) / (decimal)s.Gia),
                "banchay" => query.OrderByDescending(s => s.LaBanChay).ThenByDescending(s => s.LuotXem),
                "giatang" => query.OrderBy(s => s.GiaGiam),
                "giagiam" => query.OrderByDescending(s => s.GiaGiam),
                _ => query.OrderByDescending(s => s.Id)
            };

            return await query.ToListAsync();
        }
    }
}