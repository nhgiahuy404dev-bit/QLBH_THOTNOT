using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Models;

namespace QLBH_THOTNOT.Data
{
    public partial class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public virtual DbSet<PhieuNhap> PhieuNhaps { get; set; }
        public virtual DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
        public virtual DbSet<BaiBao> BaiBaos { get; set; }
        public virtual DbSet<DanhGium> DanhGia { get; set; }
        public virtual DbSet<DanhMuc> DanhMucs { get; set; }
        public virtual DbSet<LichSuNhapHang> LichSuNhapHangs { get; set; }
        public virtual DbSet<LienHe> LienHes { get; set; }
        public virtual DbSet<SanPham> SanPhams { get; set; }
        public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }
        public virtual DbSet<ThongKeDoanhThu> ThongKeDoanhThus { get; set; }
        public virtual DbSet<ThuongHieu> ThuongHieus { get; set; }
        public virtual DbSet<Video> Videos { get; set; }
        public virtual DbSet<YeuThich> YeuThiches { get; set; }
        public DbSet<GioHang> GioHangs { get; set; }
        public DbSet<GioHangItem> GioHangItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Ánh xạ tên bảng
            modelBuilder.Entity<GioHang>().ToTable("GioHang");
            modelBuilder.Entity<GioHangItem>().ToTable("GioHangItem");
            modelBuilder.Entity<SanPham>().ToTable("SanPham");
            modelBuilder.Entity<TaiKhoan>().ToTable("TaiKhoan");
            modelBuilder.Entity<YeuThich>().ToTable("YeuThich");
            modelBuilder.Entity<ThuongHieu>().ToTable("ThuongHieu");
            modelBuilder.Entity<DanhMuc>().ToTable("DanhMuc");
            modelBuilder.Entity<BaiBao>().ToTable("BaiBao");
            modelBuilder.Entity<DanhGium>().ToTable("DanhGia");
            modelBuilder.Entity<LichSuNhapHang>().ToTable("LichSuNhapHang");
            modelBuilder.Entity<LienHe>().ToTable("LienHe");
            modelBuilder.Entity<ThongKeDoanhThu>().ToTable("ThongKeDoanhThu");
            modelBuilder.Entity<Video>().ToTable("Video");

            // Cấu hình khóa ngoại cho GioHang
            modelBuilder.Entity<GioHang>()
                .HasOne(g => g.TaiKhoan)
                .WithMany(static t => t.GioHangs)
                .HasForeignKey(g => g.TaiKhoanId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_GioHang_TaiKhoan");

            // Cấu hình khóa ngoại cho GioHangItem
            modelBuilder.Entity<GioHangItem>()
                .HasOne(g => g.GioHang)
                .WithMany(g => g.Items)
                .HasForeignKey(g => g.GioHangId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_GioHangItem_GioHang");

            modelBuilder.Entity<GioHangItem>()
                .HasOne(g => g.SanPham)
                .WithMany(s => s.GioHangItem)
                .HasForeignKey(g => g.SanPhamId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_GioHangItem_SanPham");

            // Cấu hình khóa ngoại cho các bảng khác
            modelBuilder.Entity<BaiBao>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.BaiBaos)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_BaiBao_TaiKhoan");

            modelBuilder.Entity<DanhGium>()
                .HasOne(d => d.SanPham)
                .WithMany(p => p.DanhGia)
                .HasConstraintName("FK_DanhGia_SanPham");

            modelBuilder.Entity<DanhGium>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.DanhGia)
                .HasConstraintName("FK_DanhGia_TaiKhoan");

            modelBuilder.Entity<LichSuNhapHang>()
                .HasOne(d => d.SanPham)
                .WithMany(p => p.LichSuNhapHangs)
                .HasConstraintName("FK_LichSuNhapHang_SanPham");

            modelBuilder.Entity<LienHe>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.LienHes)
                .HasConstraintName("FK_LienHe_TaiKhoan");

            modelBuilder.Entity<SanPham>()
                .HasOne(d => d.DanhMuc)
                .WithMany(p => p.SanPhams)
                .HasConstraintName("FK_SanPham_DanhMuc");

            modelBuilder.Entity<SanPham>()
                .HasOne(d => d.ThuongHieu)
                .WithMany(p => p.SanPhams)
                .HasConstraintName("FK_SanPham_ThuongHieu");

            modelBuilder.Entity<ThongKeDoanhThu>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.ThongKeDoanhThus)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_ThongKeDoanhThu_TaiKhoan");

            modelBuilder.Entity<Video>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.Videos)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Video_TaiKhoan");

            modelBuilder.Entity<YeuThich>()
                .HasOne(d => d.SanPham)
                .WithMany(p => p.YeuThiches)
                .HasConstraintName("FK_YeuThich_SanPham");

            modelBuilder.Entity<YeuThich>()
                .HasOne(d => d.TaiKhoan)
                .WithMany(p => p.YeuThiches)
                .HasConstraintName("FK_YeuThich_TaiKhoan");

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}