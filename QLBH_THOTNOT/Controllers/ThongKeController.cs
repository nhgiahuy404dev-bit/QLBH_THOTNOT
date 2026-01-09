using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using System.Globalization;

namespace QLBH_THOTNOT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ThongKeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ThongKeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetData(string type = "30days", string from = "", string to = "")
        {
            try
            {
                // 1. Xác định khoảng thời gian
                var (fromDate, toDate) = GetDateRange(type, from, to);

                // =================================================
                // A. THỐNG KÊ BÁN HÀNG (DOANH THU & KHÁCH HÀNG)
                // =================================================
                var donHangs = await _context.GioHangs
                    .AsNoTracking()
                    .Where(g => g.NgayDat != null && g.NgayDat >= fromDate && g.NgayDat <= toDate)
                    .Include(g => g.Items)
                    .ToListAsync();

                var totalRevenue = donHangs.Sum(x => x.TongTien);
                var totalOrders = donHangs.Count;
                var totalCustomers = donHangs.Select(g => g.TaiKhoanId).Distinct().Count();

                // =================================================
                // B. THỐNG KÊ NHẬP KHO (CHI PHÍ)
                // =================================================
                var phieuNhaps = await _context.PhieuNhaps
                    .AsNoTracking()
                    .Where(p => p.NgayNhap >= fromDate && p.NgayNhap <= toDate)
                    .Include(p => p.ChiTietPhieuNhaps)
                        .ThenInclude(ct => ct.SanPham)
                    .ToListAsync();

                var totalImportCost = phieuNhaps.Sum(x => x.TongTien);
                var totalImportSlips = phieuNhaps.Count;
                var estimatedProfit = totalRevenue - totalImportCost; // Lợi nhuận gộp

                // =================================================
                // C. XỬ LÝ DỮ LIỆU BIỂU ĐỒ (CHART DATA)
                // =================================================
                // Lấy tất cả các ngày có giao dịch (Bán hoặc Nhập)
                var allDates = donHangs.Select(x => x.NgayDat!.Value.Date)
                    .Union(phieuNhaps.Select(x => x.NgayNhap.Date))
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();

                var chartLabels = new List<string>();
                var chartRevenue = new List<decimal>();
                var chartImport = new List<decimal>();
                var chartProfit = new List<decimal>();

                foreach (var date in allDates)
                {
                    var rev = donHangs.Where(x => x.NgayDat!.Value.Date == date).Sum(x => x.TongTien);
                    var imp = phieuNhaps.Where(x => x.NgayNhap.Date == date).Sum(x => x.TongTien);

                    chartLabels.Add(date.ToString("dd/MM"));
                    chartRevenue.Add(rev);
                    chartImport.Add(imp);
                    chartProfit.Add(rev - imp);
                }

                // =================================================
                // D. TOP LISTS (XẾP HẠNG)
                // =================================================

                // 1. Top Sản Phẩm Bán Chạy
                var allSalesItems = donHangs.SelectMany(g => g.Items).ToList();
                var topSalesProducts = allSalesItems
                    .GroupBy(i => i.TenSanPham)
                    .Select(g => new {
                        TenSanPham = g.Key ?? "Sản phẩm đã xóa",
                        SoLuong = g.Sum(x => x.SoLuong),
                        DoanhThu = g.Sum(x => x.SoLuong * x.GiaTaiThoiDiem)
                    })
                    .OrderByDescending(x => x.DoanhThu)
                    .Take(5)
                    .ToList();

                var topProductName = topSalesProducts.FirstOrDefault()?.TenSanPham ?? "Chưa có dữ liệu";

                // 2. Top Sản Phẩm Nhập Nhiều Nhất
                var allImportItems = phieuNhaps.SelectMany(p => p.ChiTietPhieuNhaps).ToList();
                var topImportProducts = allImportItems
                    .GroupBy(i => i.SanPham?.Ten)
                    .Select(g => new {
                        TenSanPham = g.Key ?? "Sản phẩm đã xóa",
                        SoLuong = g.Sum(x => x.SoLuongNhap),
                        TongTien = g.Sum(x => x.SoLuongNhap * x.GiaNhap)
                    })
                    .OrderByDescending(x => x.TongTien)
                    .Take(5)
                    .ToList();

                // 3. Top Phiếu Nhập Giá Trị Cao
                var topImportSlipsList = phieuNhaps
                    .OrderByDescending(p => p.TongTien)
                    .Take(5)
                    .Select(p => new {
                        MaPhieu = p.MaPhieuNhap,
                        NguoiNhap = p.NguoiNhap,
                        NgayNhap = p.NgayNhap.ToString("dd/MM/yyyy"),
                        TongTien = p.TongTien
                    })
                    .ToList();

                // 4. Top Khách Hàng VIP
                var topCustomers = donHangs
                    .GroupBy(g => g.TaiKhoanId)
                    .Select(g => new
                    {
                        HoTen = g.FirstOrDefault()?.HoTenNguoiNhan ?? "Khách vãng lai",
                        SoDon = g.Count(),
                        TongChiTieu = g.Sum(x => x.TongTien)
                    })
                    .OrderByDescending(x => x.TongChiTieu)
                    .Take(5)
                    .ToList();

                // =================================================
                // E. DỮ LIỆU BIỂU ĐỒ BỔ SUNG (TRÒN & NGANG)
                // =================================================

                // 1. Trạng thái đơn hàng (Biểu đồ tròn)
                // Nhóm theo trạng thái và đếm số lượng
                var orderStatusCounts = donHangs
                    .GroupBy(x => x.TrangThai ?? "Chờ xác nhận")
                    .ToDictionary(g => g.Key, g => g.Count());

                // 2. Thống kê Tồn kho (Biểu đồ cột ngang)
                // Lấy top 10 sản phẩm tồn nhiều nhất để vẽ biểu đồ
                var inventoryStats = await _context.SanPhams
                    .AsNoTracking()
                    .OrderByDescending(s => s.SoLuongTon)
                    .Take(10)
                    .Select(s => new { Ten = s.Ten, SoLuong = s.SoLuongTon })
                    .ToListAsync();

                return Json(new
                {
                    // KPIs
                    totalRevenue,
                    totalOrders,
                    totalCustomers,
                    totalImportCost,
                    totalImportSlips,
                    estimatedProfit,
                    topProductName,

                    // Main Chart (Dòng tiền)
                    chartLabels,
                    chartRevenue,
                    chartImport,
                    chartProfit,

                    // Lists (Top)
                    topSalesProducts,
                    topImportProducts,
                    topImportSlips = topImportSlipsList,
                    topCustomers,

                    // Extra Charts
                    orderStatusCounts, // Cho biểu đồ tròn
                    inventoryStats     // Cho biểu đồ tồn kho
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Hàm Helper xử lý ngày tháng (Giữ nguyên logic cũ)
        private static (DateTime from, DateTime to) GetDateRange(string type, string from, string to)
        {
            var today = DateTime.Today;
            var fromDate = today.AddDays(-29);
            var toDate = today.AddDays(1).AddSeconds(-1);

            switch (type.ToLower())
            {
                case "today":
                    fromDate = today;
                    break;
                case "yesterday":
                    fromDate = today.AddDays(-1);
                    toDate = today.AddSeconds(-1);
                    break;
                case "7days":
                    fromDate = today.AddDays(-6);
                    break;
                case "30days":
                    fromDate = today.AddDays(-29);
                    break;
                case "thismonth":
                    fromDate = new DateTime(today.Year, today.Month, 1);
                    break;
                case "lastmonth":
                    var last = today.AddMonths(-1);
                    fromDate = new DateTime(last.Year, last.Month, 1);
                    toDate = fromDate.AddMonths(1).AddSeconds(-1);
                    break;
                case "thisyear":
                    fromDate = new DateTime(today.Year, 1, 1);
                    break;
                case "custom":
                    if (DateTime.TryParse(from, out var f)) fromDate = f;
                    if (DateTime.TryParse(to, out var t)) toDate = t.Date.AddDays(1).AddSeconds(-1);
                    break;
            }
            return (fromDate, toDate);
        }
    }
}