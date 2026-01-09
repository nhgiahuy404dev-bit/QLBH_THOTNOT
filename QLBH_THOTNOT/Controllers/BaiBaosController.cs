using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization; // Cần thiết cho [Authorize]
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;

namespace QLBH_THOTNOT.Controllers
{
    // Đảm bảo chỉ Admin mới có quyền truy cập CRUD
    [Authorize(Roles = "Admin")]
    public class BaiBaosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public BaiBaosController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // =======================================================
        // 1. DÀNH CHO KHÁCH HÀNG (CLIENT VIEW)
        // =======================================================
        [AllowAnonymous] // Cho phép tất cả mọi người xem Blog
        public async Task<IActionResult> Index(string search)
        {
            var query = _context.BaiBaos
                .Include(b => b.TaiKhoan)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(b => b.TieuDe.Contains(search) || b.NoiDung.Contains(search));
            }

            query = query.OrderByDescending(b => b.NgayDang);
            ViewData["CurrentFilter"] = search;

            return View(await query.ToListAsync());
        }

        [AllowAnonymous] // Cho phép xem chi tiết bài viết
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var baiBao = await _context.BaiBaos
                .Include(b => b.TaiKhoan)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (baiBao == null) return NotFound();

            return View(baiBao);
        }

        // =======================================================
        // 2. DÀNH CHO ADMIN (MANAGEMENT VIEW) - VIEW DẠNG BẢNG
        // =======================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> QuanLy(string search)
        {
            var query = _context.BaiBaos
                .Include(b => b.TaiKhoan)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(b => b.TieuDe.Contains(search) || b.NoiDung.Contains(search));
            }

            query = query.OrderByDescending(b => b.NgayDang);
            ViewData["CurrentFilter"] = search;

            // Trả về View QuanLy.cshtml
            return View(await query.ToListAsync());
        }

        // GET: BaiBaos/Create
        public IActionResult Create()
        {
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "TenDangNhap");
            return View();
        }

        // POST: BaiBaos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BaiBao baiBao, IFormFile? imageFile)
        {
            ModelState.Remove("UrlHinhAnh");
            ModelState.Remove("TaiKhoan");

            if (ModelState.IsValid)
            {
                try
                {
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                        string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images/BaiBao");
                        if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                        using (var fileStream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                        {
                            await imageFile.CopyToAsync(fileStream);
                        }
                        baiBao.UrlHinhAnh = fileName;
                    }

                    if (baiBao.NgayDang == default) baiBao.NgayDang = DateTime.Now;

                    _context.Add(baiBao);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã tạo bài viết mới.";
                    return RedirectToAction(nameof(QuanLy)); // Quay về trang quản lý
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi khi tạo bài: " + ex.Message;
                }
            }
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "TenDangNhap", baiBao.TaiKhoanId);
            return View(baiBao);
        }

        // GET: BaiBaos/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var baiBao = await _context.BaiBaos.FindAsync(id);
            if (baiBao == null) return NotFound();

            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "TenDangNhap", baiBao.TaiKhoanId);
            return View(baiBao);
        }

        // POST: BaiBaos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BaiBao baiBao, IFormFile? imageFile)
        {
            if (id != baiBao.Id) return NotFound();

            ModelState.Remove("UrlHinhAnh");
            ModelState.Remove("TaiKhoan");

            if (ModelState.IsValid)
            {
                try
                {
                    var oldBaiBao = await _context.BaiBaos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        // Xóa ảnh cũ & Lưu ảnh mới
                        if (oldBaiBao != null && !string.IsNullOrEmpty(oldBaiBao.UrlHinhAnh))
                        {
                            string oldPath = Path.Combine(_webHostEnvironment.WebRootPath, "images/BaiBao", oldBaiBao.UrlHinhAnh);
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                        string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images/BaiBao");
                        if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                        using (var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                        {
                            await imageFile.CopyToAsync(stream);
                        }
                        baiBao.UrlHinhAnh = fileName;
                    }
                    else
                    {
                        baiBao.UrlHinhAnh = oldBaiBao?.UrlHinhAnh;
                    }

                    _context.Update(baiBao);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật bài viết thành công.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BaiBaoExists(baiBao.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(QuanLy)); // Quay về trang quản lý
            }
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "TenDangNhap", baiBao.TaiKhoanId);
            return View(baiBao);
        }

        // GET: BaiBaos/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var baiBao = await _context.BaiBaos.Include(b => b.TaiKhoan).FirstOrDefaultAsync(m => m.Id == id);
            if (baiBao == null) return NotFound();
            return View(baiBao);
        }

        // POST: BaiBaos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var baiBao = await _context.BaiBaos.FindAsync(id);
            if (baiBao != null)
            {
                // Xóa ảnh khỏi thư mục khi xóa bài viết (dọn rác)
                if (!string.IsNullOrEmpty(baiBao.UrlHinhAnh))
                {
                    string filePath = Path.Combine(_webHostEnvironment.WebRootPath, "images/BaiBao", baiBao.UrlHinhAnh);
                    if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
                }

                _context.BaiBaos.Remove(baiBao);
                await _context.SaveChangesAsync();
            }
            TempData["Success"] = "Đã xóa bài viết.";
            return RedirectToAction(nameof(QuanLy)); // Quay về trang quản lý
        }

        private bool BaiBaoExists(int id)
        {
            return _context.BaiBaos.Any(e => e.Id == id);
        }
    }
}