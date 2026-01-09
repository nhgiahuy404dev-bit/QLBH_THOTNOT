using System.ComponentModel.DataAnnotations;

namespace QLBH_THOTNOT.Models
{
    public class CheckoutViewModel
    {
        public GioHang GioHang { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [Display(Name = "Họ và tên")]
        public string HoTen { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        [Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng chọn phương thức giao hàng")]
        [Display(Name = "Phương thức giao hàng")]
        public string PhuongThucGiaoHang { get; set; } = null!;

        [Display(Name = "Ghi chú")]
        public string? GhiChu { get; set; }
    }
}