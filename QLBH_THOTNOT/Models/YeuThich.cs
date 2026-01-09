using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("YeuThich")]
public partial class YeuThich
{
    [Key]
    public int Id { get; set; }

    [StringLength(450)]
    public string TaiKhoanId { get; set; } = null!;

    public int SanPhamId { get; set; }

    [ForeignKey("SanPhamId")]
    [InverseProperty("YeuThiches")]
    public virtual SanPham SanPham { get; set; } = null!;

    [ForeignKey("TaiKhoanId")]
    [InverseProperty("YeuThiches")]
    public virtual TaiKhoan TaiKhoan { get; set; } = null!;
}
