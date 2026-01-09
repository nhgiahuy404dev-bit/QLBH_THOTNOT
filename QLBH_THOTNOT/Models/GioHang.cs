using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLBH_THOTNOT.Models
{
    [Table("GioHang")]
    public class GioHang
    {
        public GioHang()
        {
            Items = new List<GioHangItem>();
            TrangThai = "Chờ xác nhận";
            NgayCapNhat = DateTime.Now;
        }

        [Key]
        public int Id { get; set; }

        // Mã đơn hàng hiển thị: DH000001
        public string MaDonHang => "DH" + Id.ToString("D6");

        [Required]
        public string TaiKhoanId { get; set; } = null!;


        [ForeignKey(nameof(TaiKhoanId))]
        public virtual TaiKhoan? TaiKhoan { get; set; }
        public DateTime? NgayDat { get; set; }
        public DateTime NgayCapNhat { get; set; }

        [Required]
        [StringLength(100)]
        public string TrangThai { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TongTien { get; set; } = 0;

        public string? HoTenNguoiNhan { get; set; }
        public string? SoDienThoai { get; set; }
        public string? DiaChiGiaoHang { get; set; }
        public string? PhuongThucGiaoHang { get; set; }
        public string? GhiChu { get; set; }

        public virtual ICollection<GioHangItem> Items { get; set; }
    }
}