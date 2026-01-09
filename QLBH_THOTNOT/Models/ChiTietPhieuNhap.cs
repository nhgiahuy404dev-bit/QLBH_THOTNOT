using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLBH_THOTNOT.Models
{
    [Table("ChiTietPhieuNhap")]
    public class ChiTietPhieuNhap
    {
        [Key]
        public int Id { get; set; }
        public int PhieuNhapId { get; set; }
        public int SanPhamId { get; set; }
        public int SoLuongNhap { get; set; }
        public decimal GiaNhap { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public decimal ThanhTien { get; set; }

        [ForeignKey("PhieuNhapId")]
        public virtual PhieuNhap PhieuNhap { get; set; } = null!;

        [ForeignKey("SanPhamId")]
        public virtual SanPham SanPham { get; set; } = null!;
    }
}