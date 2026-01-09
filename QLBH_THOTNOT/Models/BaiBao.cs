using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("BaiBao")]
public partial class BaiBao
{
    [Key]
    public int Id { get; set; }

    public string TieuDe { get; set; } = null!;

    public string? NoiDung { get; set; }

    public string? UrlHinhAnh { get; set; }

    public DateTime NgayDang { get; set; }

    [StringLength(450)]
    public string? TaiKhoanId { get; set; }

    [ForeignKey("TaiKhoanId")]
    [InverseProperty("BaiBaos")]
    public virtual TaiKhoan? TaiKhoan { get; set; }
}
