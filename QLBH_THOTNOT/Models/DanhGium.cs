using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("DanhGia")]
public partial class DanhGium
{
    [Key]
    public int Id { get; set; }

    public int SanPhamId { get; set; }

    [StringLength(450)]
    public string TaiKhoanId { get; set; } = null!;

    [Required(ErrorMessage = "Điểm đánh giá là bắt buộc.")]
    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5.")]
    public int Diem { get; set; }

    [Display(Name = "Bình luận")]
    public string? BinhLuan { get; set; }

    [Display(Name = "Ngày đánh giá")]
    public DateTime NgayDanhGia { get; set; }

    // Navigation Properties
    [ForeignKey("SanPhamId")]
    [InverseProperty("DanhGia")]
    public virtual SanPham SanPham { get; set; } = null!;

    [ForeignKey("TaiKhoanId")]
    [InverseProperty("DanhGia")]
    public virtual TaiKhoan TaiKhoan { get; set; } = null!;
}