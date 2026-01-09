using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLBH_THOTNOT.Models
{
    [Table("PhieuNhap")]
    public class PhieuNhap
    {
        [Key]
        public int Id { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string MaPhieuNhap { get; set; } = null!;

        public DateTime NgayNhap { get; set; } = DateTime.Now;
        public string? NguoiNhap { get; set; }
        public string? GhiChu { get; set; }
        public decimal TongTien { get; set; }

        public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();
    }
}