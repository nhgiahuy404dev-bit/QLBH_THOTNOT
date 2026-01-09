using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System.Linq;
using System.Text.Json;

namespace QLBH_THOTNOT.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
         : base(context, logger)
        {
            _context = context;
        }

        public IActionResult Index(int pageNew = 1, int pageBestSeller = 1)
        {
            // Lấy bài báo mới nhất và 3 bài cũ
            var articles = _context.BaiBaos?.OrderByDescending(b => b.NgayDang).Take(4).ToList() ?? new List<BaiBao>();
            ViewBag.LatestArticle = articles.FirstOrDefault();
            ViewBag.OlderArticles = articles.Skip(1).Take(3).ToList();

            // Lấy danh sách thương hiệu
            // Brands list removed as per single brand requirement
            // ViewBag.Brands = _context.ThuongHieus?.ToList() ?? new List<ThuongHieu>();

            // Lấy sản phẩm mới (LaSanPhamMoi = true)
            int pageSize = 8;
            var newProducts = _context.SanPhams?
                .Where(sp => sp.LaSanPhamMoi)
                .Include(sp => sp.ThuongHieu)
                .OrderBy(sp => sp.Ten)
                .Skip((pageNew - 1) * pageSize)
                .Take(pageSize)
                .ToList() ?? new List<SanPham>();
            ViewBag.NewProducts = newProducts;
            ViewBag.NewProductsPage = pageNew;
            ViewBag.NewProductsTotal = _context.SanPhams != null
                ? (_context.SanPhams.Count(sp => sp.LaSanPhamMoi) + pageSize - 1) / pageSize
                : 0;

            // Lấy sản phẩm bán chạy (LaBanChay = true)
            var bestSellers = _context.SanPhams?
                .Where(sp => sp.LaBanChay)
                .Include(sp => sp.ThuongHieu)
                .OrderBy(sp => sp.Ten)
                .Skip((pageBestSeller - 1) * pageSize)
                .Take(pageSize)
                .ToList() ?? new List<SanPham>();
            ViewBag.BestSellers = bestSellers;
            ViewBag.BestSellersPage = pageBestSeller;
            ViewBag.BestSellersTotal = _context.SanPhams != null
                ? (_context.SanPhams.Count(sp => sp.LaBanChay) + pageSize - 1) / pageSize
                : 0;

            // Lấy video nổi bật
            ViewBag.Videos = _context.Videos?.OrderByDescending(v => v.Id).Take(3).ToList() ?? new List<Video>();

            // Giỏ hàng
            GioHang gioHang;
            try
            {
                var gioHangJson = HttpContext.Session.GetString("GioHang");
                gioHang = !string.IsNullOrEmpty(gioHangJson)
                    ? JsonSerializer.Deserialize<GioHang>(gioHangJson)
                    : new GioHang { Items = new List<GioHangItem>() };
            }
            catch (JsonException)
            {
                gioHang = new GioHang { Items = new List<GioHangItem>() };
            }
            ViewBag.CartCount = gioHang.Items?.Sum(i => i.SoLuong) ?? 0;

            return View();
        }
    }
}