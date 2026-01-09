namespace QLBH_THOTNOT.Models
{
    public class DanhGiaViewModel
    {
        public int Id { get; set; }
        public int SanPhamId { get; set; }
        public string TaiKhoanId { get; set; }
        public string UserName { get; set; } // Thuộc tính để lưu tên người dùng
        public int Diem { get; set; }
        public string BinhLuan { get; set; }
        public DateTime NgayDanhGia { get; set; }
    }
}