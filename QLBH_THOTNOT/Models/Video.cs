using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("Video")]
public partial class Video
{
    [Key]
    public int Id { get; set; }

    public string TieuDe { get; set; } = null!;

    public string UrlYouTube { get; set; } = null!;

    public string? MoTa { get; set; }

    [StringLength(450)]
    public string? TaiKhoanId { get; set; }

    [ForeignKey("TaiKhoanId")]
    [InverseProperty("Videos")]
    public virtual TaiKhoan? TaiKhoan { get; set; }
}
