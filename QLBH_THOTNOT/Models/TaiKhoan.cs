using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("TaiKhoan")]
public partial class TaiKhoan
{
    [Key]
    public string Id { get; set; } = null!;

    [StringLength(256)]
    public string TenDangNhap { get; set; } = null!;

    [StringLength(256)]
    public string Email { get; set; } = null!;

    public string MatKhauHash { get; set; } = null!;

    public string? HoTen { get; set; }

    public string? DiaChi { get; set; }

    public string? SoDienThoai { get; set; }

    [StringLength(50)]
    public string VaiTro { get; set; } = null!;

    // **[ĐÃ BỔ SUNG]** Thuộc tính trạng thái hoạt động
    [Required]
    [Column(TypeName = "bit")]
    public bool IsActive { get; set; } = true; // Mặc định là Hoạt động

    // Các mối quan hệ (InverseProperty)
    [InverseProperty("TaiKhoan")]
    public virtual ICollection<BaiBao> BaiBaos { get; set; } = new List<BaiBao>();

    [InverseProperty("TaiKhoan")]
    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();


    [InverseProperty("TaiKhoan")]
    public virtual ICollection<LienHe> LienHes { get; set; } = new List<LienHe>();

    [InverseProperty("TaiKhoan")]
    public virtual ICollection<ThongKeDoanhThu> ThongKeDoanhThus { get; set; } = new List<ThongKeDoanhThu>();

    [InverseProperty("TaiKhoan")]
    public virtual ICollection<Video> Videos { get; set; } = new List<Video>();

    [InverseProperty("TaiKhoan")]
    public virtual ICollection<YeuThich> YeuThiches { get; set; } = new List<YeuThich>();

    public string? UrlHinhAnh { get; set; }

    [InverseProperty("TaiKhoan")]
    public virtual ICollection<GioHang> GioHangs { get; set; } = new List<GioHang>();
}