using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QLBH_THOTNOT.Models;

namespace QLBH_THOTNOT.Models
{
    [Table("GioHangItem")]
    public class GioHangItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int GioHangId { get; set; }

        [Required]
        public int SanPhamId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int SoLuong { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal GiaTaiThoiDiem { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? GiaGoc { get; set; }

        public string? TenSanPham { get; set; }

        public string? UrlHinhAnh { get; set; }

        [ForeignKey("GioHangId")]
        public virtual GioHang? GioHang { get; set; }

        [ForeignKey("SanPhamId")]
        public virtual SanPham? SanPham { get; set; }
    }
}