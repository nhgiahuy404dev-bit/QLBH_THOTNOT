using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("LichSuNhapHang")]
public partial class LichSuNhapHang
{
    [Key]
    public int Id { get; set; }

    public int SanPhamId { get; set; }

    public int SoLuongNhap { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaNhap { get; set; }

    public DateTime NgayNhap { get; set; }

    [ForeignKey("SanPhamId")]
    [InverseProperty("LichSuNhapHangs")]
    public virtual SanPham SanPham { get; set; } = null!;
}
