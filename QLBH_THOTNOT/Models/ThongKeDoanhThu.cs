using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("ThongKeDoanhThu")]
public partial class ThongKeDoanhThu
{
    [Key]
    public int Id { get; set; }

    public DateTime NgayThongKe { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DoanhThuBan { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DoanhThuNhap { get; set; }

    [StringLength(450)]
    public string? TaiKhoanId { get; set; }

    [ForeignKey("TaiKhoanId")]
    [InverseProperty("ThongKeDoanhThus")]
    public virtual TaiKhoan? TaiKhoan { get; set; }
}
