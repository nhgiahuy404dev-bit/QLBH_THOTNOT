using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QLBH_THOTNOT.Controllers
{
    public class ThuongHieuxController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ThuongHieuxController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: ThuongHieux
        // GET: ThuongHieux
        public async Task<IActionResult> Index(char? letter)
        {
            var thuongHieus = await _context.ThuongHieus
                .OrderBy(th => th.Ten)
                .ToListAsync();

            // Nếu có lọc theo chữ cái
            if (letter.HasValue)
            {
                char l = char.ToUpper(letter.Value);
                if (l >= 'A' && l <= 'Z')
                {
                    thuongHieus = thuongHieus
                        .Where(th => !string.IsNullOrEmpty(th.Ten) &&
                                    char.ToUpper(RemoveDiacritics(th.Ten.Trim()).FirstOrDefault()) == l)
                        .ToList();
                }
                else if (letter == '#')
                {
                    thuongHieus = thuongHieus
                        .Where(th => string.IsNullOrEmpty(th.Ten) ||
                                    !char.IsLetter(RemoveDiacritics(th.Ten.Trim()).FirstOrDefault()))
                        .ToList();
                }

                ViewData["Letter"] = letter;
            }

            return View(thuongHieus);
        }

        // Thêm hàm hỗ trợ bỏ dấu (có thể để trong Controller hoặc Helper)
        private static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var c in normalized)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }
        // GET: ThuongHieux/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var thuongHieu = await _context.ThuongHieus
                .FirstOrDefaultAsync(m => m.Id == id);
            if (thuongHieu == null)
            {
                return NotFound();
            }

            return View(thuongHieu);
        }

        // GET: ThuongHieux/Create
        public IActionResult Create()
        {
            return View();
        }
        // GET: ThuongHieu/QuanLy
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> QuanLy()
        {
            var thuongHieus = await _context.ThuongHieus.ToListAsync();
            return View(thuongHieus);
        }
        // POST: ThuongHieux/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Ten,UrlLogo,MoTa")] ThuongHieu thuongHieu)
        {
            if (ModelState.IsValid)
            {
                _context.Add(thuongHieu);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(thuongHieu);
        }

        // GET: ThuongHieux/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var thuongHieu = await _context.ThuongHieus.FindAsync(id);
            if (thuongHieu == null)
            {
                return NotFound();
            }
            return View(thuongHieu);
        }

        // POST: ThuongHieux/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ten,UrlLogo,MoTa")] ThuongHieu thuongHieu)
        {
            if (id != thuongHieu.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(thuongHieu);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ThuongHieuExists(thuongHieu.Id))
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
            return View(thuongHieu);
        }

        // GET: ThuongHieux/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var thuongHieu = await _context.ThuongHieus
                .FirstOrDefaultAsync(m => m.Id == id);
            if (thuongHieu == null)
            {
                return NotFound();
            }

            return View(thuongHieu);
        }

        // POST: ThuongHieux/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var thuongHieu = await _context.ThuongHieus.FindAsync(id);
            if (thuongHieu != null)
            {
                _context.ThuongHieus.Remove(thuongHieu);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ThuongHieuExists(int id)
        {
            return _context.ThuongHieus.Any(e => e.Id == id);
        }
    }
}
