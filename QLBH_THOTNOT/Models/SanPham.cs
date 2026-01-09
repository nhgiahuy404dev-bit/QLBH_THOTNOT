using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLBH_THOTNOT.Models
{
    [Table("SanPham")]
    public partial class SanPham
    {
        [Key]
        [Display(Name = "Mã sản phẩm")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Tên sản phẩm phải từ 3 đến 200 ký tự.")]
        [Display(Name = "Tên sản phẩm")]
        public string Ten { get; set; } = null!;

        [Required(ErrorMessage = "Giá bán là bắt buộc.")]
        [Range(1000, 999999999, ErrorMessage = "Giá bán phải từ 1.000 đến 999.999.999 VNĐ.")]
        [Column(TypeName = "decimal(18, 2)")]
        [Display(Name = "Giá bán")]
        [DataType(DataType.Currency)]
        public decimal Gia { get; set; }

        [Display(Name = "Mô tả")]
        [StringLength(5000, ErrorMessage = "Mô tả không được vượt quá 5000 ký tự.")]
        public string? MoTa { get; set; }

        [Display(Name = "Hình ảnh")]
        public string? UrlHinhAnh { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thương hiệu.")]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thương hiệu hợp lệ.")]
        [Display(Name = "Thương hiệu")]
        public int ThuongHieuId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ.")]
        [Display(Name = "Danh mục")]
        public int DanhMucId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn không được âm.")]
        [Display(Name = "Số lượng tồn")]
        public int SoLuongTon { get; set; } = 0;

        [Display(Name = "Lượt xem")]
        public int LuotXem { get; set; } = 0;

        [Display(Name = "Sản phẩm mới")]
        public bool LaSanPhamMoi { get; set; } = false;

        [Display(Name = "Bán chạy")]
        public bool LaBanChay { get; set; } = false;

        [Range(0, 999999999, ErrorMessage = "Giá giảm phải lớn hơn 0 và nhỏ hơn giá gốc.")]
        [Column(TypeName = "decimal(18, 2)")]
        [Display(Name = "Giá giảm")]
        [DataType(DataType.Currency)]

        public decimal? GiaGiam { get; set; }

        // Navigation Properties
        [InverseProperty("SanPham")]
        [Display(Name = "Đánh giá")]
        public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();
        [BindNever]
        [ForeignKey("DanhMucId")]
        [InverseProperty("SanPhams")]
        public virtual DanhMuc? DanhMuc { get; set; } = null!;

        [InverseProperty("SanPham")]
        public virtual ICollection<LichSuNhapHang> LichSuNhapHangs { get; set; } = new List<LichSuNhapHang>();
        [BindNever]
        [ForeignKey("ThuongHieuId")]
        [InverseProperty("SanPhams")]
        public virtual ThuongHieu? ThuongHieu { get; set; } = null!;

        [InverseProperty("SanPham")]
        public virtual ICollection<YeuThich> YeuThiches { get; set; } = new List<YeuThich>();

        [InverseProperty("SanPham")]
        public virtual ICollection<GioHangItem> GioHangItem { get; set; } = new List<GioHangItem>();
        [NotMapped] // Không lưu vào DB
        [Range(0, 100, ErrorMessage = "Phần trăm giảm phải từ 0 đến 100.")]
        public double? GiamPhanTram { get; set; }
    }
}