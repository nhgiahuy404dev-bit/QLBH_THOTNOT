using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models
{
    [Table("LienHe")]
    public partial class LienHe
    {
        [Key]
        [Display(Name = "Mã liên hệ")]
        public int Id { get; set; }

        [StringLength(450)]
        [Display(Name = "Tài khoản gửi")]
        public string? TaiKhoanId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ Email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [Display(Name = "Email người gửi")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập nội dung liên hệ.")]
        [Display(Name = "Nội dung liên hệ")]
        public string NoiDung { get; set; } = null!;

        [Display(Name = "Ngày gửi")]
        [DataType(DataType.DateTime)]
        public DateTime NgayGui { get; set; }

        [Display(Name = "Nội dung phản hồi")]
        public string? PhanHoi { get; set; }

        [Display(Name = "Ngày phản hồi")]
        [DataType(DataType.DateTime)]
        public DateTime? NgayPhanHoi { get; set; }

        // Liên kết với bảng Tài Khoản (khóa ngoại)
        [ForeignKey("TaiKhoanId")]
        [InverseProperty("LienHes")]
        [Display(Name = "Người gửi")]
        public virtual TaiKhoan? TaiKhoan { get; set; }
    }
}
