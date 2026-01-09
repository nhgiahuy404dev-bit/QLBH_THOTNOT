using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("ThuongHieu")]
public partial class ThuongHieu
{
    [Key]
    public int Id { get; set; }

    public string Ten { get; set; } = null!;

    public string? UrlLogo { get; set; }

    public string? MoTa { get; set; }

    [InverseProperty("ThuongHieu")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
