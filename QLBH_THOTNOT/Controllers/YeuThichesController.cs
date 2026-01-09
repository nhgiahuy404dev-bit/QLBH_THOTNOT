using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;

namespace QLBH_THOTNOT.Controllers
{
    public class YeuThichesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public YeuThichesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: YeuThiches
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return View(new List<SanPham>()); // Trả về danh sách rỗng nếu không có userId
            }

            var yeuThiches = await _context.YeuThiches
                .Where(y => y.TaiKhoanId == userId)
                .Include(y => y.SanPham)
                    .ThenInclude(s => s.ThuongHieu)
                .Include(y => y.SanPham)
                    .ThenInclude(s => s.DanhMuc)
                .Select(y => y.SanPham)
                .ToListAsync();

            return View(yeuThiches);
        }

        // GET: YeuThiches/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var yeuThich = await _context.YeuThiches
                .Include(y => y.SanPham)
                .Include(y => y.TaiKhoan)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (yeuThich == null)
            {
                return NotFound();
            }

            return View(yeuThich);
        }

        // GET: YeuThiches/Create
        public IActionResult Create()
        {
            ViewData["SanPhamId"] = new SelectList(_context.SanPhams, "Id", "Ten");
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "Id");
            return View();
        }

        // POST: YeuThiches/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,TaiKhoanId,SanPhamId")] YeuThich yeuThich)
        {
            if (ModelState.IsValid)
            {
                _context.Add(yeuThich);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["SanPhamId"] = new SelectList(_context.SanPhams, "Id", "Ten", yeuThich.SanPhamId);
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "Id", yeuThich.TaiKhoanId);
            return View(yeuThich);
        }

        // GET: YeuThiches/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var yeuThich = await _context.YeuThiches.FindAsync(id);
            if (yeuThich == null)
            {
                return NotFound();
            }
            ViewData["SanPhamId"] = new SelectList(_context.SanPhams, "Id", "Ten", yeuThich.SanPhamId);
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "Id", yeuThich.TaiKhoanId);
            return View(yeuThich);
        }

        // POST: YeuThiches/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,TaiKhoanId,SanPhamId")] YeuThich yeuThich)
        {
            if (id != yeuThich.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(yeuThich);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!YeuThichExists(yeuThich.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["SanPhamId"] = new SelectList(_context.SanPhams, "Id", "Ten", yeuThich.SanPhamId);
            ViewData["TaiKhoanId"] = new SelectList(_context.TaiKhoans, "Id", "Id", yeuThich.TaiKhoanId);
            return View(yeuThich);
        }

        // GET: YeuThiches/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var yeuThich = await _context.YeuThiches
                .Include(y => y.SanPham)
                .Include(y => y.TaiKhoan)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (yeuThich == null)
            {
                return NotFound();
            }

            return View(yeuThich);
        }

        // POST: YeuThiches/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var yeuThich = await _context.YeuThiches.FindAsync(id);
            if (yeuThich != null)
            {
                _context.YeuThiches.Remove(yeuThich);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool YeuThichExists(int id)
        {
            return _context.YeuThiches.Any(e => e.Id == id);
        }
    }
}