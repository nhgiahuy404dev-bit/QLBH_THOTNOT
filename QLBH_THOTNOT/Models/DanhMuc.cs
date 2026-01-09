using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace QLBH_THOTNOT.Models;

[Table("DanhMuc")]
public partial class DanhMuc
{
    [Key]
    public int Id { get; set; }

    public string Ten { get; set; } = null!;

    [InverseProperty("DanhMuc")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
