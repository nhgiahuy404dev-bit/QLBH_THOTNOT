
namespace QLBH_THOTNOT.Models.ViewModels
{
    public class KhuyenMaiViewModel
    {
        public List<SanPham> SanPhams { get; set; } = new();
        public List<ThuongHieu> ThuongHieus { get; set; } = new();
        public List<DanhMuc> DanhMucs { get; set; } = new();
        public int? ThuongHieuId { get; set; }
        public int? DanhMucId { get; set; }
        public string Sort { get; set; } = "";
    }
}