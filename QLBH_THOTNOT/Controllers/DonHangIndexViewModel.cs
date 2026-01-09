// Controllers/DonHangController.cs

namespace QLBH_THOTNOT.Controllers
{
    internal class DonHangIndexViewModel
    {
        public int Id { get; set; }
        public string MaDonHang { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; }
        public int SoLuongSanPham { get; set; }
    }
}